using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericSumThrowRowsAllocationTests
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

        @CHAINS@
        """;

    private static readonly (string Name, string[] Steps)[] Layouts =
    [
        ("select-select", ["S1", "S2"]),
        ("select-select-select", ["S1", "S2", "S3"]),
        ("select-where", ["S1", "W1"]),
        ("select-where-select", ["S1", "W1", "S2"]),
        ("where-select-select", ["W0", "S1", "S2"]),
        ("select-select-where", ["S1", "S2", "W1"]),
    ];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    public void NoMidRunThrowOfAGenericSumChainAllocatesMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, links, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(links, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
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

    private static (string Source, int Links, int Sites) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var links = 0;
        var index = 0;
        var shapes =
            from overList in new[] { false, true }
            from layout in Layouts
            where !overList || layout.Name is "select-where" or "select-select"
            from slot in new[] { "s1", "s2", "s3", "w0", "w1" }
            where layout.Steps.Contains(Step(slot))
            select (overList, layout, slot);
        foreach (var (overList, layout, slot) in shapes)
        {
            var name = string.Join(' ', "Sum", overList ? "list" : "array", layout.Name, slot);
            calls.Append("S" + index + ".Run(\"" + name + "\");\n");
            chains.Append(Site(index++, overList, layout.Steps, slot));
            links += layout.Steps.Length + 1;
        }

        var source = Program
            .Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal);
        return (source, links, index);
    }

    private static string Step(string slot) => slot switch
    {
        "s1" => "S1",
        "s2" => "S2",
        "s3" => "S3",
        "w0" => "W0",
        _ => "W1",
    };

    private static string Site(int index, bool overList, string[] steps, string slot)
    {
        var root = overList ? "List<T>" : "T[]";
        var parameters = root + " a, Func<T, int> s1, Func<int, int> s2, Func<int, int> s3, "
            + "Func<T, bool> w0, Func<int, bool> w1";
        var fluent = "a";
        var called = "a";
        foreach (var step in steps)
        {
            var (method, name) = step[0] == 'S' ? ("Select", "s" + step[1]) : ("Where", "w" + step[1]);
            fluent += "." + method + "(" + name + ")";
            called = "Enumerable." + method + "(" + called + ", " + name + ")";
        }

        return "static class S" + index + "\n{\n"
            + "    static void Fused<T>(" + parameters + ")\n    {\n        _ = " + fluent + ".Sum();\n    }\n\n"
            + "    static void Linq<T>(" + parameters + ")\n    {\n"
            + "        _ = Enumerable.Sum(" + called + ");\n    }\n\n"
            + "    public static void Run(string name)\n    {\n"
            + "        Go<int>(name, " + Values(overList, slot) + ");\n    }\n\n"
            + "    static void Go<T>(string name, " + parameters + ") =>\n"
            + "        Cost.Compare(name, () => Fused(a, s1, s2, s3, w0, w1), () => Linq(a, s1, s2, s3, w0, w1));\n}\n";
    }

    private static string Values(bool overList, string slot)
    {
        var thrower = "x => throw new InvalidOperationException(\"lambda\")";
        string Pick(string name, string plain) => slot == name ? thrower : plain;
        return string.Join(
            ", ",
            overList ? "new(new int[3])" : "new int[3]",
            Pick("s1", "x => x"),
            Pick("s2", "x => x"),
            Pick("s3", "x => x"),
            Pick("w0", "x => true"),
            Pick("w1", "x => true"));
    }
}
