using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ThrowingPathAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        @CALLS@

        static class Cost
        {
            public static void Compare(string name, Action generated, Action linq)
            {
                var (bytes, text) = Of(generated);
                var (expected, message) = Of(linq);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + text + "|" + message);
            }

            private static (long Bytes, string Text) Of(Action go)
            {
                var text = "answered";
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Exception? caught = null;
                    try { go(); }
                    catch (InvalidOperationException raised) { caught = raised; }
                    catch (ArgumentNullException raised) { caught = raised; }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                    if (caught is not null) text = caught.GetType().Name + " " + caught.Message;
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

    private static readonly (string Name, string Fluent, string Static)[] Layouts =
    [
        ("where", "a.Where(p)", "Enumerable.Where(a, p)"),
        ("select", "a.Select(f)", "Enumerable.Select(a, f)"),
        ("select-where", "a.Select(f).Where(p)", "Enumerable.Where(Enumerable.Select(a, f), p)"),
        ("where-select", "a.Where(p).Select(f)", "Enumerable.Select(Enumerable.Where(a, p), f)"),
        ("select-select", "a.Select(f).Select(f)", "Enumerable.Select(Enumerable.Select(a, f), f)"),
    ];

    private static readonly Path[] Raising =
    [
        new("First", false, 0, true),
        new("Last", false, 0, true),
        new("First", true, 2, false),
        new("Last", true, 2, false),
        new("Single", false, 0, true),
        new("Single", false, 2, true),
        new("SingleOrDefault", false, 2, true),
        new("Single", true, 2, false),
        new("Single", true, 2, true),
        new("SingleOrDefault", true, 2, true),
    ];

    private static readonly Path[] NullArguments =
    [
        .. new[] { "a", "p", "f" }.SelectMany(missing => new Path[]
        {
            new("First", false, 2, true, missing),
            new("Single", true, 2, true, missing),
        }),
        .. new[] { "First", "FirstOrDefault", "Last", "LastOrDefault", "Single", "SingleOrDefault" }
            .Select(method => new Path(method, true, 2, true, "q")),
    ];

    private static readonly string[] Elements = ["int", "Big"];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    public void NoThrowingPathAllocatesMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, links, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(links, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(sites, rows.Length);
        var keys = properties.Contains("-p:UseSystemResourceKeys=true");
        Assert.All(rows, row => Assert.Equal(Compared(row[4], keys), Compared(row[3], keys)));
        Assert.All(rows, row => Assert.NotEqual("answered", row[3]));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row.Take(3)));
        Assert.Equal(string.Empty, string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static string Compared(string text, bool resourceKeys) =>
        resourceKeys && text.StartsWith("InvalidOperationException ", StringComparison.Ordinal)
            ? "InvalidOperationException"
            : text;

    private static IEnumerable<Path> Paths(string element, (string Name, string Fluent, string Static) layout)
    {
        var nulls = element == "int"
            ? NullArguments.Where(
                path => path.Missing is "a" or "q" || layout.Fluent.Contains("(" + path.Missing + ")"))
            : [];
        return Raising.Concat(nulls);
    }

    private static (string Source, int Links, int Sites) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var links = 0;
        var index = 0;
        var shapes =
            from element in Elements
            from generic in new[] { false, true }
            from overList in new[] { false, true }
            from layout in Layouts
            from path in Paths(element, layout)
            select (element, generic, overList, layout, path);
        foreach (var (element, generic, overList, layout, path) in shapes)
        {
            var name = string.Join(' ', element, generic ? "generic" : "closed", overList ? "list" : "array",
                layout.Name, path.Method, path.Takes, path.Elements, path.Missing);
            calls.Append("S" + index + ".Run(\"" + name + "\");\n");
            chains.Append(Site(index++, element, generic, overList, layout, path));
            links += layout.Fluent.Split('.').Length;
        }

        var source = Program
            .Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal);
        return (source, links, index);
    }

    private static string Site(
        int index,
        string element,
        bool generic,
        bool overList,
        (string Name, string Fluent, string Static) layout,
        Path path)
    {
        var type = generic ? "T" : element;
        var root = overList ? "List<" + type + ">" : type + "[]";
        var parameters = root + " a, Func<" + type + ", bool> p, Func<" + type + ", " + type + "> f, Func<" + type
            + ", bool> q";
        var fluent = layout.Fluent + "." + path.Method + (path.Takes ? "(q)" : "()");
        var called = "Enumerable." + path.Method + "(" + layout.Static + (path.Takes ? ", q)" : ")");
        var values = "new " + element + "[" + path.Elements + "]";
        var arguments = string.Join(
            ", ",
            path.Given("a", overList ? "new List<" + element + ">(" + values + ")" : values),
            path.Given("p", "x => true"),
            path.Given("f", "x => x"),
            path.Given("q", "x => " + (path.Accepts ? "true" : "false")));
        var open = generic ? "<T>" : string.Empty;
        return "static class S" + index + "\n{\n"
            + "    static void Fused" + open + "(" + parameters + ") => _ = " + fluent + ";\n\n"
            + "    static void Linq" + open + "(" + parameters + ") => _ = " + called + ";\n\n"
            + "    public static void Run(string name)\n    {\n"
            + "        Go" + (generic ? "<" + element + ">" : string.Empty) + "(name, " + arguments + ");\n    }\n\n"
            + "    static void Go" + open + "(string name, " + parameters + ") =>\n"
            + "        Cost.Compare(name, () => Fused(a, p, f, q), () => Linq(a, p, f, q));\n}\n";
    }

    private sealed record Path(string Method, bool Takes, int Elements, bool Accepts, string Missing = "")
    {
        public string Given(string parameter, string value) => Missing == parameter ? "null!" : value;
    }
}
