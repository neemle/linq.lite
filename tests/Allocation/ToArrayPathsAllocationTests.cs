using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToArrayPathsAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        @CALLS@

        static class Cost
        {
            public static void Compare(string name, Func<object?> generated, Func<object?> linq)
            {
                var (bytes, text) = Of(generated);
                var (expected, message) = Of(linq);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + text + "|" + message);
            }

            private static (long Bytes, string Text) Of(Func<object?> go)
            {
                var text = "answered";
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Exception? caught = null;
                    object? result = null;
                    try { result = go(); }
                    catch (InvalidOperationException raised) { caught = raised; }
                    catch (ArgumentNullException raised) { caught = raised; }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                    if (caught is not null) text = caught.GetType().Name + " " + caught.Message;
                    else if (result is Array array) text = "answered " + array.GetType() + " " + array.Length;
                }

                return (least, text);
            }
        }

        [InlineArray(1024)]
        struct Big
        {
            private long first;
        }

        @CHAINS@
        """;

    private static readonly Layout[] Layouts =
    [
        new("where", "a.Where(p)", "Enumerable.Where(a, p)"),
        new("select", "a.Select(f)", "Enumerable.Select(a, f)"),
        new("select-where", "a.Select(f).Where(p)", "Enumerable.Where(Enumerable.Select(a, f), p)"),
        new("where-select", "a.Where(p).Select(f)", "Enumerable.Select(Enumerable.Where(a, p), f)"),
        new("select-select", "a.Select(f).Select(f)", "Enumerable.Select(Enumerable.Select(a, f), f)"),
        new("where-where", "a.Where(p).Where(p)", "Enumerable.Where(Enumerable.Where(a, p), p)"),
    ];

    private static readonly Path[] Paths =
    [
        new("answered", 3, "true"),
        new("answered many", 100, "true"),
        new("answered none kept", 3, "false"),
        new("answered empty", 0, "true"),
        new("throws on the third element of the predicate", 3, "true", Throws: "p"),
        new("throws on the third element of the selector", 3, "true", Throws: "f"),
        new("null root", 3, "true", Missing: "a"),
        new("null predicate", 3, "true", Missing: "p"),
        new("null selector", 3, "true", Missing: "f"),
        new("list changed by the predicate", 3, "true", Changes: "p"),
        new("list changed by the selector", 3, "true", Changes: "f"),
    ];

    private static readonly string[] Elements = ["int", "Big"];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    public void NoPathOfAToArrayChainAllocatesMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        Assert.Equal(sites, rows.Length);
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row.Take(3)));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static bool Mentions(Layout layout, string stage) =>
        stage is "" || layout.Fluent.Contains("(" + stage + ")");

    private static bool Fits(Shape shape)
    {
        var (path, layout) = (shape.Path, shape.Layout);
        var listOfInt = shape.OverList && shape.Element == "int";
        var changed = path.Changes is "" || (listOfInt && Mentions(layout, path.Changes));
        return (path.Missing == "a" || Mentions(layout, path.Missing)) && Mentions(layout, path.Throws) && changed;
    }

    private static IEnumerable<Shape> Shapes() =>
        from element in Elements
        from generic in new[] { false, true }
        from overList in new[] { false, true }
        from layout in Layouts
        from path in Paths
        select new Shape(element, generic, overList, layout, path) into shape
        where Fits(shape)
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
        var type = shape.Type;
        var parameters = shape.Root + " a, Func<" + type + ", bool> p, Func<" + type + ", " + type + "> f";
        var open = shape.Generic ? "<T>" : string.Empty;
        return "static class S" + index + "\n{\n"
            + "    static " + type + "[] Fused" + open + "(" + parameters + ") =>\n        "
            + shape.Layout.Fluent + ".ToArray();\n\n"
            + "    static " + type + "[] Linq" + open + "(" + parameters + ") =>\n        Enumerable.ToArray("
            + shape.Layout.Static + ");\n\n"
            + Run(shape);
    }

    private static string Run(Shape shape)
    {
        var (element, path) = (shape.Element, shape.Path);
        var call = shape.Generic ? "<" + element + ">" : string.Empty;
        var reset = (path.Throws.Length > 0 ? "n = 0; " : string.Empty)
            + (path.Changes.Length > 0 ? "a = " + shape.Made + "; " : string.Empty);
        return "    public static void Run(string name)\n    {\n"
            + (path.Throws.Length > 0 ? "        var n = 0;\n" : string.Empty)
            + "        " + shape.Closed + " a = " + path.Given("a", shape.Made) + ";\n"
            + "        Func<" + element + ", bool> p = " + path.Given("p", Lambda(path, "p")) + ";\n"
            + "        Func<" + element + ", " + element + "> f = " + path.Given("f", Lambda(path, "f")) + ";\n"
            + "        Cost.Compare(\n            name,\n"
            + "            () => { " + reset + "return Fused" + call + "(a, p, f); },\n"
            + "            () => { " + reset + "return Linq" + call + "(a, p, f); });\n    }\n}\n";
    }

    private static string Lambda(Path path, string name)
    {
        const string Boom = "throw new InvalidOperationException(\"boom\")";
        var fallback = name == "p" ? path.Accepts : "x";
        if (path.Throws == name)
        {
            return "x => ++n == 3 ? " + Boom + " : " + fallback;
        }

        return path.Changes == name ? "x => { a.Add(default); return " + fallback + "; }" : "x => " + fallback;
    }

    private sealed record Layout(string Name, string Fluent, string Static);

    private sealed record Shape(string Element, bool Generic, bool OverList, Layout Layout, Path Path)
    {
        public string Type => Generic ? "T" : Element;

        public string Root => OverList ? "List<" + Type + ">" : Type + "[]";

        public string Closed => OverList ? "List<" + Element + ">" : Element + "[]";

        public string Made
        {
            get
            {
                var values = "new " + Element + "[" + Path.Elements + "]";
                return OverList ? "new List<" + Element + ">(" + values + ")" : values;
            }
        }

        public string Name => string.Join(
            ' ', Element, Generic ? "generic" : "closed", OverList ? "list" : "array", Layout.Name, Path.Name);
    }

    private sealed record Path(
        string Name,
        int Elements,
        string Accepts,
        string Missing = "",
        string Throws = "",
        string Changes = "")
    {
        public string Given(string parameter, string value) => Missing == parameter ? "null!" : value;
    }
}
