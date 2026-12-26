using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmptyArrayRowsAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@

        static class Cost
        {
            public static void Pair(string name, Action<bool> generated, Action<bool> linq)
            {
                var single = Row(name, generated, linq, false);
                var pair = Row(name, generated, linq, true);
                Console.WriteLine(name + "|" + single + "|" + pair);
            }

            private static string Row(string name, Action<bool> generated, Action<bool> linq, bool both)
            {
                var (bytes, text) = Of(generated, both);
                var (expected, message) = Of(linq, both);
                return bytes + "|" + expected + "|" + text + "|" + message;
            }

            private static (long Bytes, string Text) Of(Action<bool> go, bool both)
            {
                var text = "answered";
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    try { go(true); }
                    catch (InvalidOperationException raised) { text = raised.Message; }
                    if (both) go(false);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                }

                return (least, text);
            }

            public static void Steady(string name, Action generated, Action linq)
            {
                Console.WriteLine(name + "|" + Bytes(generated) + "|" + Bytes(linq));
            }

            private static long Bytes(Action go)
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
    ];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void AnEmptyArrayAllocatesNoMoreThanSystemLinqWhenAnArgumentThrowsAtAnyLinkOrIsNestedOrFollowsAThrow(
        params string[] properties)
    {
        var (source, throwing, steady, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(sites, Parity.InterceptorCount(result.GeneratedFiles));
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        var rows = lines.Where(line => line.Length == 9).ToArray();
        var flat = lines.Where(line => line.Length == 3).ToArray();
        Assert.Equal(throwing, rows.Length);
        Assert.Equal(steady, flat.Length);
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2]) || Bytes(row[5]) > Bytes(row[6]))
            .Select(row => string.Join(' ', row.Take(3)) + " pair " + row[5] + " " + row[6])
            .Concat(flat.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row)));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static (string Source, int Throwing, int Steady, int Sites) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var throwing = 0;
        var steady = 0;
        var sites = 0;
        var index = 0;
        foreach (var (name, links) in Layouts)
        {
            foreach (var generic in new[] { false, true })
            {
                var kind = generic ? "generic " : "closed ";
                for (var at = 1; at <= links.Length + 1; at++)
                {
                    var where = at == links.Length + 1 ? "terminal" : at.ToString(CultureInfo.InvariantCulture);
                    calls.Append("S" + index + ".Run(\"" + kind + name + " throws at " + where + "\");\n");
                    chains.Append(Site(index++, links, at, generic, "throwing"));
                    sites += links.Length + 1;
                    throwing++;
                }

                calls.Append("S" + index + ".Run(\"" + kind + name + " after a throw\");\n");
                chains.Append(Site(index++, links, links.Length, generic, "after"));
                throwing++;
                calls.Append("S" + index + ".Run(\"" + kind + name + " nested\");\n");
                chains.Append(Site(index++, links, links.Length, generic, "nested"));
                sites += 2 * (links.Length + 1);
                steady++;
            }
        }

        return (Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal), throwing, steady, sites);
    }

    private static string Chain(string[] links, int at, string mode, bool fluent)
    {
        var text = "a";
        for (var link = 1; link <= links.Length; link++)
        {
            var plain = links[link - 1] == "Where" ? "p" : "f";
            var argument = link != at ? plain : mode == "nested"
                ? "(deep > 0 ? Inner" + plain.ToUpperInvariant() + (fluent ? "F" : "L")
                    + "(a, f, p, deep - 1) : " + plain + ")"
                : "Pick.Of(fail, " + plain + ")";
            text = fluent
                ? text + "." + links[link - 1] + "(" + argument + ")"
                : "Enumerable." + links[link - 1] + "(" + text + ", " + argument + ")";
        }

        var last = mode == "nested" || at != links.Length + 1 ? "p" : "Pick.Of(fail, p)";
        return fluent ? text + ".Count(" + last + ")" : "Enumerable.Count(" + text + ", " + last + ")";
    }

    private static string Site(int index, string[] links, int at, bool generic, string mode)
    {
        var open = generic ? "<T>" : string.Empty;
        var type = generic ? "T" : "int";
        var element = generic ? "<int>" : string.Empty;
        var function = "Func<" + type + ", " + type + ">";
        var parameters = "(" + type + "[] a, " + function + " f, Func<" + type + ", bool> p, int deep, bool fail)";
        var text = "static class S" + index + "\n{\n"
            + "    static int Fused" + open + parameters + " =>\n        " + Chain(links, at, mode, true) + ";\n\n"
            + "    static int Linq" + open + parameters + " =>\n        " + Chain(links, at, mode, false) + ";\n\n";
        if (mode == "nested")
        {
            foreach (var (letter, name) in new[] { ("P", "p"), ("F", "f") })
            {
                foreach (var (side, method) in new[] { ("F", "Fused"), ("L", "Linq") })
                {
                    var delegateType = letter == "P" ? "Func<" + type + ", bool>" : "Func<" + type + ", " + type + ">";
                    text += "    static " + delegateType + " Inner" + letter + side + open + "(" + type
                        + "[] a, " + function + " f, Func<" + type + ", bool> p, int deep)\n    {\n        "
                        + method + "(a, f, p, deep, false);\n        return " + name + ";\n    }\n\n";
                }
            }
        }

        var root = mode == "after" ? "fail ? some : none" : "none";
        var run = mode == "nested"
            ? "Cost.Steady(name, () => Fused" + element + "(none, f, p, 1, false),"
                + " () => Linq" + element + "(none, f, p, 1, false))"
            : "Cost.Pair(name, fail => Fused" + element + "(" + root + ", f, p, 0, fail),"
                + " fail => Linq" + element + "(" + root + ", f, p, 0, fail))";
        return text + "    public static void Run(string name)\n    {\n"
            + "        var some = new[] { 1, 2, 3 };\n        var none = new int[0];\n"
            + "        Func<int, int> f = x => x;\n        Func<int, bool> p = x => true;\n"
            + "        " + run + ";\n    }\n}\n";
    }
}
