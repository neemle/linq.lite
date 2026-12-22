using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericSpareChainAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var numbers = new[] { 1, 2, 3 };
        Func<int, int> same = x => x;
        Func<int, string> text = x => "v";
        Func<int, long> wide = x => x;
        Func<string, bool> any = x => true;
        Func<long, bool> big = x => true;
        Func<int, bool> yes = x => true;
        Console.WriteLine("thrash " + Cost.Steady(() =>
        {
            Thrash.Run(numbers, same, same);
            Thrash.Run(numbers, same, text);
            Thrash.Run(numbers, same, wide);
        }));
        Console.WriteLine("thrash-where " + Cost.Steady(() =>
        {
            Thrash.Where(numbers, same, text, any);
            Thrash.Where(numbers, same, wide, big);
            Thrash.Where(numbers, same, same, yes);
        }));
        @CALLS@

        static class Cost
        {
            public static void First(string name, Action generated, Action linq)
            {
                var first = Of(generated);
                var second = Of(generated);
                var linqFirst = Of(linq);
                var linqSecond = Of(linq);
                Console.WriteLine(name + "|" + first + "|" + linqFirst + "|" + second + "|" + linqSecond);
            }

            public static long Steady(Action alternate)
            {
                for (var warm = 0; warm < 200; warm++) alternate();
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var round = 0; round < 2000; round++) alternate();
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }

            private static long Of(Action go)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                go();
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }

        static class Thrash
        {
            public static U Run<T, U>(T[] a, Func<T, T> f, Func<T, U> g) =>
                a.Select(f).Select(g).ElementAtOrDefault(0)!;

            public static U Where<T, U>(T[] a, Func<T, T> f, Func<T, U> g, Func<U, bool> p) =>
                a.Select(f).Select(g).Where(p).ElementAtOrDefault(0)!;
        }

        @CHAINS@
        """;

    // The first call of a site may meet a growth of a table of the runtime on the measuring thread, of a few
    // kilobytes, in closed chains as well as in generic ones; the second call, which is the steady one, has none.
    private const long RuntimeGrowth = 8192;

    private static readonly int[] Levels = [2, 3, 5, 8];

    private static readonly (string Name, string Call)[] Terminals =
    [
        ("Count", ".Count()"),
        ("ElementAtOrDefault", ".ElementAtOrDefault(1)"),
        ("ToList", ".ToList()"),
    ];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void AlternatingElementTypesAtOneLevelAllocateNothingAndTheFirstCallOfAChainAllocatesNoMoreThanSystemLinq(
        params string[] properties)
    {
        var (source, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("thrash 0", lines);
        Assert.Contains("thrash-where 0", lines);
        var rows = lines.Where(line => line.Contains('|')).Select(line => line.Split('|')).ToArray();
        Assert.Equal(sites, rows.Length);
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2]) + RuntimeGrowth || Bytes(row[3]) > Bytes(row[4]))
            .Select(row => string.Join(' ', row));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static (string Source, int Sites) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var index = 0;
        foreach (var level in Levels)
        {
            foreach (var (name, call) in Terminals)
            {
                calls.Append("C" + index + ".Run(\"" + name + " " + level + "\");\n");
                chains.Append(Site(index++, level, name, call));
            }
        }

        return (Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal), index);
    }

    private static string Site(int index, int level, string terminal, string call)
    {
        var fluent = "a" + string.Concat(Enumerable.Repeat(".Select(f)", level));
        var linq = Enumerable.Range(0, level)
            .Aggregate("a", (inner, link) => "Enumerable.Select(" + inner + ", f)");
        var extra = terminal == "ElementAtOrDefault" ? ", 1" : string.Empty;
        return "static class C" + index + "\n{\n"
            + "    static void Fused<T>(T[] a, Func<T, T> f)\n    {\n        _ = " + fluent + call + ";\n    }\n\n"
            + "    static void Linq<T>(T[] a, Func<T, T> f)\n    {\n        _ = Enumerable." + terminal
            + "(" + linq + extra + ");\n    }\n\n"
            + "    public static void Run(string name) =>\n"
            + "        Cost.First(\n            name,\n            () => Fused(new[] { 1, 2, 3 }, x => x),\n"
            + "            () => Linq(new[] { 1, 2, 3 }, x => x));\n}\n";
    }
}
