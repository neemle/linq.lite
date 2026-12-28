using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MinMaxPathsAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@

        static class Cost
        {
            public static void Compare(string name, Func<int> generated, Func<int> linq)
            {
                var (bytes, text) = Of(generated);
                var (expected, message) = Of(linq);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + text + "|" + message);
            }

            private static (long Bytes, string Text) Of(Func<int> go)
            {
                var text = "answered";
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Exception? caught = null;
                    var result = 0;
                    try { result = go(); }
                    catch (InvalidOperationException raised) { caught = raised; }
                    catch (ArgumentNullException raised) { caught = raised; }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                    if (caught is not null) text = caught.GetType().Name + " " + caught.Message;
                    else text = "answered " + result;
                }

                return (least, text);
            }
        }

        @CHAINS@
        """;

    private static readonly string[] Layouts = ["S", "WS", "SW", "SS", "WW", "SWS", "WSWS", "KT", "SK", "WK", "WKS"];

    private static readonly Path[] Paths =
    [
        new("answered", 3),
        new("answered many", 100),
        new("empty", 0),
        new("none kept", 3, Rejects: true),
        new("null root", 3, Missing: -1),
        .. from at in Enumerable.Range(0, 7)
           from path in new[]
           {
               new Path("null lambda at " + at, 3, Missing: at),
               new Path("throws on the third element at " + at, 3, Throws: at),
               new Path("list changed by the lambda at " + at, 3, Changes: at),
           }
           select path,
    ];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    public void NoPathOfAMinOrMaxChainAllocatesMoreThanTheSameSystemLinqCallAndAnAnswerAllocatesNothing(
        params string[] properties)
    {
        var (source, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        TestContext.Current.TestOutputHelper?.WriteLine(result.BuildLog + result.Output);
        Assert.Equal(0, result.ExitCode);
        Assert.NotEmpty(result.GeneratedFiles);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        Assert.Equal(sites, rows.Length);
        Assert.Equal(0, rows.Count(row => row[4] != row[3]));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row.Take(3)))
            .ToList();
        Assert.True(over.Count == 0, string.Join(Environment.NewLine, over));
        var answered = rows.Where(row => row[3].StartsWith("answered", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(answered);
        var allocating = answered.Where(row => Bytes(row[1]) != 0).Select(row => row[0]).ToList();
        Assert.True(allocating.Count == 0, string.Join(Environment.NewLine, allocating));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static IEnumerable<Shape> Shapes() =>
        from method in new[] { "Min", "Max" }
        from generic in new[] { false, true }
        from overList in new[] { false, true }
        from layout in Layouts
        from path in Paths
        select new Shape(method, generic, overList, layout, path) into shape
        where shape.Fits
        select shape;

    private static (string Source, int Sites) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var index = 0;
        foreach (var shape in Shapes())
        {
            calls.Append("S" + index + ".Run(\"" + shape.Name + "\");\n");
            chains.Append(Site(index++, shape));
        }

        var source = Program
            .Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal);
        return (source, index);
    }

    private static string Site(int index, Shape shape)
    {
        var open = shape.Generic ? "<T>" : string.Empty;
        return "static class S" + index + "\n{\n"
            + "    static int Fused" + open + shape.Parameters + " =>\n        a" + shape.Fluent + "."
            + shape.Method + "();\n\n"
            + "    static int Linq" + open + shape.Parameters + " =>\n        Enumerable." + shape.Method + "("
            + shape.Static + ");\n\n"
            + Run(shape);
    }

    private static string Run(Shape shape)
    {
        var path = shape.Path;
        var call = shape.Generic ? "<int>" : string.Empty;
        var arguments = string.Concat(Enumerable.Range(0, shape.Layout.Length).Select(at => ", d" + at));
        var reset = (path.Throws >= 0 ? "n = 0; " : string.Empty)
            + (path.Changes >= 0 ? "a = " + shape.Made + "; " : string.Empty);
        return "    public static void Run(string name)\n    {\n"
            + (path.Throws >= 0 ? "        var n = 0;\n" : string.Empty)
            + "        " + shape.Closed + " a = " + (path.Missing == -1 ? "null!" : shape.Made) + ";\n"
            + shape.Lambdas
            + "        Cost.Compare(\n            name,\n"
            + "            () => { " + reset + "return Fused" + call + "(a" + arguments + "); },\n"
            + "            () => { " + reset + "return Linq" + call + "(a" + arguments + "); });\n    }\n}\n";
    }

    private sealed record Shape(string Method, bool Generic, bool OverList, string Layout, Path Path)
    {
        public bool Fits => CanBeBuilt && ReachesOnlyItsOwnLinks;

        private bool CanBeBuilt
        {
            get
            {
                var typed = !Generic || Layout.Contains('S');
                var rejects = !Path.Rejects || Layout.Contains('W');
                var changes = Path.Changes < 0 || OverList && !GrowsForEver;
                return typed && rejects && changes;
            }
        }

        // Behind a Select, a Skip reads the list by its live count: a lambda that adds to it never ends, in
        // System.Linq too.
        private bool GrowsForEver => Layout == "SK";

        private bool ReachesOnlyItsOwnLinks =>
            Math.Max(Path.Missing, Math.Max(Path.Throws, Path.Changes)) is var link && link < Layout.Length
            && (link < 0 || !LayoutLinks.Counts(Layout[link]));

        public string Name => string.Join(
            ' ', Method, Generic ? "generic" : "closed", OverList ? "list" : "array", Layout, Path.Name);

        public string Closed => OverList ? "List<int>" : "int[]";

        public string Made => OverList
            ? "new List<int>(new int[" + Path.Elements + "])"
            : "new int[" + Path.Elements + "]";

        public string Fluent => LayoutLinks.Fluent(Layout);

        public string Static => LayoutLinks.Static(Layout, "a");

        public string Parameters
        {
            get
            {
                var root = Generic ? "T" : "int";
                var seen = false;
                var text = new StringBuilder((OverList ? "List<" + root + ">" : root + "[]") + " a");
                for (var at = 0; at < Layout.Length; at++)
                {
                    var input = seen ? "int" : root;
                    text.Append(", Func<" + input + ", " + (Layout[at] == 'W' ? "bool" : "int") + "> d" + at);
                    seen |= Layout[at] == 'S';
                }

                return "(" + text + ")";
            }
        }

        public string Lambdas
        {
            get
            {
                var text = new StringBuilder();
                for (var at = 0; at < Layout.Length; at++)
                {
                    var output = Layout[at] == 'W' ? "bool" : "int";
                    text.Append("        Func<int, " + output + "> d" + at + " = " + Lambda(at) + ";\n");
                }

                return text.ToString();
            }
        }

        private string Lambda(int at)
        {
            const string Boom = "throw new InvalidOperationException(\"boom\")";
            if (Path.Missing == at)
            {
                return "null!";
            }

            var kept = Path.Rejects ? "false" : "true";
            var body = Layout[at] == 'W' ? kept : "x";
            if (Path.Throws == at)
            {
                return "x => ++n == 3 ? " + Boom + " : " + body;
            }

            return Path.Changes == at ? "x => { a.Add(default); return " + body + "; }" : "x => " + body;
        }
    }

    private sealed record Path(
        string Name,
        int Elements,
        bool Rejects = false,
        int Missing = -2,
        int Throws = -1,
        int Changes = -1);
}
