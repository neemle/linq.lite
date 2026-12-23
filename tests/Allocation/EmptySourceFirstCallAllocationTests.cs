using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmptySourceFirstCallAllocationTests
{
    private const string GeneratedFirst = "generated-first";

    private const string LinqFirst = "linq-first";

    private static readonly (string Name, string Fluent, string Static)[] Chains =
    [
        ("where-count", ".Where(p).Count()", "Enumerable.Count(Enumerable.Where(items, p))"),
        (
            "where-select-count",
            ".Where(p).Select(f).Count()",
            "Enumerable.Count(Enumerable.Select(Enumerable.Where(items, p), f))"),
        (
            "select-where-count",
            ".Select(f).Where(p).Count()",
            "Enumerable.Count(Enumerable.Where(Enumerable.Select(items, f), p))"),
    ];

    private static readonly string[] Kinds = ["closed value", "generic value", "generic reference"];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    public void TheFirstAndTheLaterCallOverAnEmptySourceAllocateNoMoreThanTheSameSystemLinqCall(
        params string[] properties)
    {
        var (source, rows) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        Assert.Equal(rows * SegmentedRowProcesses.FreshProcesses, lines.Length);
        var least = lines.GroupBy(parts => parts[0]).ToDictionary(row => row.Key, Least);
        Assert.Equal(rows, least.Count);
        var pairs = least.Keys
            .Where(name => name.EndsWith(GeneratedFirst, StringComparison.Ordinal))
            .SelectMany(name => Pairs(name, least))
            .ToArray();
        var over = pairs.Where(pair => pair.Generated > pair.Linq)
            .Select(pair => pair.Name + " " + pair.Generated + "/" + pair.Linq);
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long[] Least(IEnumerable<string[]> runs) => runs
        .Select(parts => parts.Skip(1).Select(text => long.Parse(text, CultureInfo.InvariantCulture)).ToArray())
        .Aggregate((least, run) => [.. least.Zip(run, Math.Min)]);

    private static (string Name, long Generated, long Linq)[] Pairs(
        string generatedFirst,
        Dictionary<string, long[]> least)
    {
        var shape = generatedFirst[..^GeneratedFirst.Length];
        var first = least[generatedFirst];
        var second = least[shape + LinqFirst];
        return
        [
            (shape + "cold", first[0], second[1]),
            (shape + "later after the generated call", first[2], first[3]),
            (shape + "later after the System.Linq call", second[2], second[3]),
        ];
    }

    private static (string Source, int Rows) Source()
    {
        var names = new List<string>();
        var rows = new List<string>();
        var shapes =
            from list in new[] { false, true }
            from kind in Kinds
            from chain in Chains
            from order in new[] { GeneratedFirst, LinqFirst }
            select (list, kind, chain, order);
        foreach (var (list, kind, chain, order) in shapes)
        {
            names.Add((list ? "list " : "array ") + kind + " " + chain.Name + " " + order);
            rows.Add(Row(rows.Count, list, kind, (chain.Fluent, chain.Static), order == GeneratedFirst));
        }

        return (SegmentedRowProcesses.Program(names, rows), rows.Count);
    }

    private static string Row(
        int index,
        bool list,
        string kind,
        (string Fluent, string Static) chain,
        bool generatedFirst)
    {
        var (g, l) = ("G" + index, "L" + index);
        var declared = kind.EndsWith("reference", StringComparison.Ordinal) ? "sealed class " : "struct ";
        var generic = kind.StartsWith("generic", StringComparison.Ordinal);
        var generated = "() => _ = Gen" + (generic ? "<" + g + ">" : string.Empty) + "(generated, pg, fg)";
        var linq = "() => _ = Lin" + (generic ? "<" + l + ">" : string.Empty) + "(linq, pl, fl)";
        var runs = generatedFirst
            ? new[] { ("first", generated), ("firstLinq", linq) }
            : new[] { ("firstLinq", linq), ("first", generated) };
        return declared + g + " { }\n" + declared + l + " { }\n\n"
            + "static class Row" + index + "\n{\n"
            + "    static int Gen" + Parameters(list, generic, g) + " => items" + chain.Fluent + ";\n\n"
            + "    static int Lin" + Parameters(list, generic, l) + " => " + chain.Static + ";\n\n"
            + "    public static void Run(string name, bool print)\n    {\n"
            + "        var generated = " + Empty(list, g) + ";\n"
            + "        var linq = " + Empty(list, l) + ";\n"
            + "        Func<" + g + ", bool> pg = x => true;\n"
            + "        Func<" + l + ", bool> pl = x => true;\n"
            + "        Func<" + g + ", " + g + "> fg = x => x;\n"
            + "        Func<" + l + ", " + l + "> fl = x => x;\n"
            + string.Concat(runs.Select(run => "        var " + run.Item1 + " = Cost.Of(" + run.Item2 + ");\n"))
            + "        var again = Cost.Of(" + generated + ");\n"
            + "        var againLinq = Cost.Of(" + linq + ");\n"
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq));\n"
            + "    }\n}\n";
    }

    private static string Parameters(bool list, bool generic, string type)
    {
        var item = generic ? "T" : type;
        var root = list ? "List<" + item + ">" : item + "[]";
        return (generic ? "<T>" : string.Empty) + "(" + root + " items, Func<" + item + ", bool> p, Func<" + item
            + ", " + item + "> f)";
    }

    private static string Empty(bool list, string type) => list ? "new List<" + type + ">()" : "new " + type + "[0]";
}
