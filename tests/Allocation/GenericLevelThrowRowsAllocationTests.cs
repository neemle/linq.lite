using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericLevelThrowRowsAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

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
                    catch (Exception raised) { caught = raised; }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                    if (caught is not null) text = caught.GetType().Name + " " + caught.Message;
                }

                return (least, text);
            }
        }

        sealed class Bomb : IEquatable<Bomb>
        {
            public bool Equals(Bomb? other) => throw new InvalidOperationException("equals");
        }

        @CHAINS@
        """;

    private static readonly int[] Levels = [2, 3, 5, 8];

    private static readonly string[] Faults = ["null", "lambda", "equals"];

    private static readonly (string Name, string Call)[] Terminals =
    [
        ("Count", ".Count()"),
        ("ElementAtOrDefault", ".ElementAtOrDefault(1)"),
        ("ToList", ".ToList()"),
        ("Contains", ".Contains(value)"),
    ];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    public void ANullSelectorOrAThrowingLambdaAtAnyLevelAllocatesNoMoreThanTheSameSystemLinqCall(
        params string[] properties)
    {
        var (source, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(sites, rows.Length);
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        Assert.All(rows, row => Assert.NotEqual("answered", row[3]));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row.Take(3)));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static (string Source, int Sites) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var index = 0;
        var rows =
            from level in Levels
            from fault in Faults
            from at in Enumerable.Range(0, level)
            from terminal in Terminals
            where (fault == "equals") == (terminal.Name == "Contains") && (fault != "equals" || at == 0)
            select (level, fault, at, terminal);
        foreach (var (level, fault, at, terminal) in rows)
        {
            var name = string.Join(' ', terminal.Name, level, fault, at);
            calls.Append("S" + index + ".Run(\"" + name + "\");\n");
            chains.Append(Site(index++, level, terminal, fault, at));
        }

        return (Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal), index);
    }

    private static string Lambdas(int level, string fault, int at)
    {
        var broken = fault == "null" ? "null!" : "x => throw new InvalidOperationException(\"lambda\")";
        return string.Join(", ", Enumerable.Range(0, level).Select(index => index == at && fault != "equals"
            ? broken
            : "x => x"));
    }

    private static string Site(int index, int level, (string Name, string Call) terminal, string fault, int at)
    {
        var element = fault == "equals" ? "Bomb" : "int";
        var items = fault == "equals" ? "new Bomb[] { new(), new(), new() }" : "new int[3]";
        var selects = string.Concat(Enumerable.Range(0, level).Select(link => ".Select(fs[" + link + "])"));
        var called = Enumerable.Range(0, level)
            .Aggregate("a", (inner, link) => "Enumerable.Select(" + inner + ", fs[" + link + "])");
        var extra = terminal.Name switch
        {
            "ElementAtOrDefault" => ", 1",
            "Contains" => ", value",
            _ => string.Empty,
        };
        var linq = "Enumerable." + terminal.Name + "(" + called + extra + ")";
        var functions = "new Func<" + element + ", " + element + ">[] { " + Lambdas(level, fault, at) + " }";
        var value = fault == "equals" ? "new Bomb()" : "default";
        return "static class S" + index + "\n{\n"
            + "    static void Fused<T>(T[] a, Func<T, T>[] fs, T value)\n    {\n        _ = a" + selects
            + terminal.Call + ";\n    }\n\n"
            + "    static void Linq<T>(T[] a, Func<T, T>[] fs, T value)\n    {\n        _ = " + linq + ";\n    }\n\n"
            + "    public static void Run(string name)\n    {\n"
            + "        Go<" + element + ">(name, " + items + ", " + functions + ", " + value + ");\n    }\n\n"
            + "    static void Go<T>(string name, T[] a, Func<T, T>[] fs, T value) =>\n"
            + "        Cost.Compare(name, () => Fused(a, fs, value), () => Linq(a, fs, value));\n}\n";
    }
}
