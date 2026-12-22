using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToArrayEmptyArrayRowsAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@

        static class Cost
        {
            public static void Pair(string name, Func<bool, object> generated, Func<bool, object> linq)
            {
                var single = Row(generated, linq, false);
                var pair = Row(generated, linq, true);
                Console.WriteLine(name + "|" + single + "|" + pair);
            }

            private static string Row(Func<bool, object> generated, Func<bool, object> linq, bool both)
            {
                var (bytes, text, shape) = Of(generated, both);
                var (expected, message, expectedShape) = Of(linq, both);
                return bytes + "|" + expected + "|" + text + "|" + message + "|" + shape + "|" + expectedShape;
            }

            private static (long Bytes, string Text, string Shape) Of(Func<bool, object> go, bool both)
            {
                var text = "answered";
                var shape = "none";
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    try { go(true); }
                    catch (InvalidOperationException raised) { text = raised.Message; }
                    catch (ArgumentNullException raised) { text = raised.GetType().Name + " " + raised.ParamName; }
                    object? last = null;
                    if (both) last = go(false);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                    if (last is Array array) shape = array.GetType() + " " + array.Length;
                }

                return (least, text, shape);
            }

            public static void Steady(string name, Func<object> generated, Func<object> linq)
            {
                Console.WriteLine(name + "|" + Bytes(generated) + "|" + Bytes(linq) + "|" + Shape(generated)
                    + "|" + Shape(linq));
            }

            private static string Shape(Func<object> go) =>
                go() is Array array ? array.GetType() + " " + array.Length : "-";

            private static long Bytes(Func<object> go)
            {
                for (var warm = 0; warm < 100; warm++) go();
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var round = 0; round < 1000; round++) go();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 1000;
            }
        }

        static class Pick
        {
            public static D Of<D>(bool fail, D value) => fail ? throw new InvalidOperationException("argument") : value;

            public static D Null<D>(bool fail, D value) where D : class => fail ? null! : value;
        }

        @CHAINS@
        """;

    private static readonly (string Name, string[] Links)[] Layouts =
    [
        ("where", ["Where"]),
        ("select", ["Select"]),
        ("select-where", ["Select", "Where"]),
        ("where-select", ["Where", "Select"]),
        ("select-select", ["Select", "Select"]),
        ("select-select-select-where", ["Select", "Select", "Select", "Where"]),
        ("eight selects", [.. Enumerable.Repeat("Select", 8)]),
        ("nine selects", [.. Enumerable.Repeat("Select", 9)]),
    ];

    private static readonly string[] Modes = ["throwing", "null"];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void AToArrayChainOverAnEmptyArrayAllocatesNoMoreThanSystemLinqWhateverItsArgumentsDo(
        params string[] properties)
    {
        var (source, throwing, steady) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        var rows = lines.Where(line => line.Length == 13).ToArray();
        var flat = lines.Where(line => line.Length == 5).ToArray();
        Assert.Equal(throwing, rows.Length);
        Assert.Equal(steady, flat.Length);
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        Assert.All(rows, row => Assert.Equal(row[6], row[5]));
        Assert.All(rows, row => Assert.Equal(row[12], row[11]));
        Assert.All(flat, row => Assert.Equal(row[4], row[3]));
        Assert.All(flat, row => Assert.Contains("[] 0", row[3], StringComparison.Ordinal));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2]) || Bytes(row[7]) > Bytes(row[8]))
            .Select(row => string.Join(' ', row.Take(3)) + " pair " + row[7] + " " + row[8])
            .Concat(flat.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row)));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static (string Source, int Throwing, int Steady) Source()
    {
        var plan = new Plan();
        foreach (var (name, links) in Layouts)
        {
            foreach (var generic in new[] { false, true })
            {
                AddLayout(plan, name, links, generic);
            }
        }

        return (Program.Replace("@CALLS@", plan.Calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", plan.Chains.ToString(), StringComparison.Ordinal), plan.Throwing, plan.Steady);
    }

    private static void AddLayout(Plan plan, string name, string[] links, bool generic)
    {
        var kind = (generic ? "generic " : "closed ") + name;
        foreach (var mode in Modes)
        {
            foreach (var at in Links(links))
            {
                plan.Add(kind + " " + mode + " at " + at, links, at, generic, mode);
            }
        }

        plan.Add(kind + " after a throw", links, 1, generic, "after");
        plan.Add(kind + " nested", links, links.Length, generic, "nested");
    }

    private static IEnumerable<int> Links(string[] links) =>
        Enumerable.Range(1, Math.Min(4, links.Length)).Concat([links.Length]).Distinct();

    private static string Argument(string plain, string mode, bool fluent) => mode switch
    {
        "nested" => "(deep > 0 ? Inner" + plain.ToUpperInvariant() + (fluent ? "F" : "L")
            + "(a, f, p, deep - 1) : " + plain + ")",
        "null" => "Pick.Null(fail, " + plain + ")",
        _ => "Pick.Of(fail, " + plain + ")",
    };

    private static string Chain(string[] links, int at, string mode, bool fluent)
    {
        var text = "a";
        for (var link = 1; link <= links.Length; link++)
        {
            var plain = links[link - 1] == "Where" ? "p" : "f";
            var argument = link != at ? plain : Argument(plain, mode, fluent);
            text = fluent
                ? text + "." + links[link - 1] + "(" + argument + ")"
                : "Enumerable." + links[link - 1] + "(" + text + ", " + argument + ")";
        }

        return fluent ? text + ".ToArray()" : "Enumerable.ToArray(" + text + ")";
    }

    private static string Site(int index, string[] links, int at, bool generic, string mode)
    {
        var open = generic ? "<T>" : string.Empty;
        var type = generic ? "T" : "int";
        var function = "Func<" + type + ", " + type + ">";
        var parameters = "(" + type + "[] a, " + function + " f, Func<" + type + ", bool> p, int deep, bool fail)";
        return "static class S" + index + "\n{\n"
            + "    static " + type + "[] Fused" + open + parameters + " =>\n        "
            + Chain(links, at, mode, true) + ";\n\n"
            + "    static " + type + "[] Linq" + open + parameters + " =>\n        "
            + Chain(links, at, mode, false) + ";\n\n"
            + (mode == "nested" ? Inners(type, open, function) : string.Empty)
            + Run(mode, generic);
    }

    private static string Inners(string type, string open, string function)
    {
        var text = new StringBuilder();
        foreach (var (letter, name) in new[] { ("P", "p"), ("F", "f") })
        {
            foreach (var (side, method) in new[] { ("F", "Fused"), ("L", "Linq") })
            {
                var delegateType = letter == "P" ? "Func<" + type + ", bool>" : function;
                text.Append("    static " + delegateType + " Inner" + letter + side + open + "(" + type
                    + "[] a, " + function + " f, Func<" + type + ", bool> p, int deep)\n    {\n        "
                    + method + "(a, f, p, deep, false);\n        return " + name + ";\n    }\n\n");
            }
        }

        return text.ToString();
    }

    private static string Run(string mode, bool generic)
    {
        var element = generic ? "<int>" : string.Empty;
        var root = mode == "after" ? "fail ? some : none" : "none";
        var run = mode == "nested"
            ? "Cost.Steady(name, () => Fused" + element + "(none, f, p, 1, false),"
                + " () => Linq" + element + "(none, f, p, 1, false))"
            : "Cost.Pair(name, fail => Fused" + element + "(" + root + ", f, p, 0, fail),"
                + " fail => Linq" + element + "(" + root + ", f, p, 0, fail))";
        return "    public static void Run(string name)\n    {\n"
            + "        var some = new[] { 1, 2, 3 };\n        var none = new int[0];\n"
            + "        Func<int, int> f = x => x;\n        Func<int, bool> p = x => true;\n"
            + "        " + run + ";\n    }\n}\n";
    }

    private sealed class Plan
    {
        private int index;

        public StringBuilder Calls { get; } = new();

        public StringBuilder Chains { get; } = new();

        public int Throwing { get; private set; }

        public int Steady { get; private set; }

        public void Add(string label, string[] links, int at, bool generic, string mode)
        {
            Calls.Append("S" + index + ".Run(\"" + label + "\");\n");
            Chains.Append(Site(index++, links, at, generic, mode));
            if (mode == "nested")
            {
                Steady++;
            }
            else
            {
                Throwing++;
            }
        }
    }
}
