using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmptyArrayThrowThenEmptyAllocationTests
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
                var (bytes, text) = Of(generated);
                var (expected, message) = Of(linq);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + text + "|" + message);
            }

            private static (long Bytes, string Text) Of(Action<bool> go)
            {
                var text = "answered";
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    try { go(true); }
                    catch (InvalidOperationException raised) { text = raised.Message; }
                    go(false);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                }

                return (least, text);
            }
        }

        static class Pick
        {
            public static D Of<D>(bool fail, D value) => fail ? throw new InvalidOperationException("argument") : value;
        }

        @CHAINS@
        """;

    private static readonly int[] Wheres = [0, 1, 2, 8, 17];

    // The abandoned root is 16 bytes plus 8 bytes per field; System.Linq's first iterator is 48 bytes. The bound is
    // 8 bytes for every Where beyond one, as docs/units.md derives it for generic chains (closed chains are below it).
    private static long Allowed(int wheres) => 8L * Math.Max(0, wheres - 1);

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void AThrowAtLinkOneThenAnEmptyCallCostsNoMoreThanSystemLinqPlusEightBytesPerWhereBeyondOne(
        params string[] properties)
    {
        var (source, names) = Source();

        var result = ConsumerBuild.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(names.Count, rows.Length);
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        Assert.All(rows, row => Assert.NotEqual("answered", row[3]));
        var over = rows
            .Where(row => Bytes(row[1]) > Bytes(row[2]) + Allowed(names[row[0]]))
            .Select(row => string.Join(' ', row.Take(3)) + " allowed " + Allowed(names[row[0]]));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static (string Source, Dictionary<string, int> Names) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var names = new Dictionary<string, int>();
        var index = 0;
        foreach (var wheres in Wheres)
        {
            foreach (var generic in new[] { false, true })
            {
                var name = (generic ? "generic" : "closed") + " select and " + wheres + " wheres";
                names[name] = wheres;
                calls.Append("S" + index + ".Run(\"" + name + "\");\n");
                chains.Append(Site(index++, wheres, generic));
            }
        }

        return (Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal), names);
    }

    private static string Chain(int wheres, bool fluent)
    {
        var text = fluent ? "a.Select(f)" : "Enumerable.Select(a, f)";
        for (var where = 1; where <= wheres; where++)
        {
            var argument = where == 1 ? "Pick.Of(fail, p)" : "p";
            text = fluent
                ? text + ".Where(" + argument + ")"
                : "Enumerable.Where(" + text + ", " + argument + ")";
        }

        var last = wheres == 0 ? "Pick.Of(fail, p)" : "p";
        return fluent ? text + ".Count(" + last + ")" : "Enumerable.Count(" + text + ", " + last + ")";
    }

    private static string Site(int index, int wheres, bool generic)
    {
        var type = generic ? "T" : "int";
        var open = generic ? "<T>" : string.Empty;
        var element = generic ? "<int>" : string.Empty;
        var function = "Func<" + type + ", " + type + ">";
        var parameters = "(" + type + "[] a, " + function + " f, Func<" + type + ", bool> p, bool fail)";
        return "static class S" + index + "\n{\n"
            + "    static int Fused" + open + parameters + " =>\n        " + Chain(wheres, true) + ";\n\n"
            + "    static int Linq" + open + parameters + " =>\n        " + Chain(wheres, false) + ";\n\n"
            + "    public static void Run(string name)\n    {\n"
            + "        var some = new[] { 1, 2, 3 };\n        var none = new int[0];\n"
            + "        Func<int, int> f = x => x;\n        Func<int, bool> p = x => true;\n"
            + "        Cost.Pair(name, fail => Fused" + element + "(fail ? some : none, f, p, fail),\n"
            + "            fail => Linq" + element + "(fail ? some : none, f, p, fail));\n    }\n}\n";
    }
}
