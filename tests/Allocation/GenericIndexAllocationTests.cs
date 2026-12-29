using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// Generic sites with an index form, each row in its own process: first, steady and throwing calls.
public sealed class GenericIndexAllocationTests
{
    private const string GeneratedFirst = "generated-first";

    private const string LinqFirst = "linq-first";

    private static readonly (string Name, string Fluent, string Static)[] Chains =
    [
        (
            "held-index-where",
            ".Select(f).Where(x).Count()",
            "Enumerable.Count(Enumerable.Where(Enumerable.Select(items, f), x))"),
        (
            "first-index-select",
            ".Select(y).Where(p).Count()",
            "Enumerable.Count(Enumerable.Where(Enumerable.Select(items, y), p))"),
        (
            "index-select-behind-select",
            ".Select(f).Select(y).Count()",
            "Enumerable.Count(Enumerable.Select(Enumerable.Select(items, f), y))"),
        (
            "select-over-an-index-form-behind-select",
            ".Select(f).Where(x).Select(f).Count()",
            "Enumerable.Count(Enumerable.Select(Enumerable.Where(Enumerable.Select(items, f), x), f))"),
    ];

    private const string Measure = """
        static class Least
        {
            public static long Of(Action go)
            {
                for (var warm = 0; warm < 100; warm++) go();
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++) least = Math.Min(least, Cost.Of(go));
                return least;
            }

            public static Action Caught(Action go) => () =>
            {
                try { go(); }
                catch (InvalidOperationException) { }
            };
        }

        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    public void AGenericIndexChainAllocatesNoMoreThanSystemLinqColdAndThrowingAndNothingAfterWarmUp(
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
        var least = lines.GroupBy(parts => parts[0]).ToDictionary(row => row.Key, Smallest);
        var over = least.Keys
            .Where(name => name.EndsWith(GeneratedFirst, StringComparison.Ordinal))
            .SelectMany(name => Over(name, least))
            .ToArray();
        Assert.True(over.Length == 0, string.Join(Environment.NewLine, over));
    }

    private static long[] Smallest(IEnumerable<string[]> runs) => runs
        .Select(parts => parts.Skip(1).Select(text => long.Parse(text, CultureInfo.InvariantCulture)).ToArray())
        .Aggregate((least, run) => [.. least.Zip(run, Math.Min)]);

    private static IEnumerable<string> Over(string generatedFirst, Dictionary<string, long[]> least)
    {
        var shape = generatedFirst[..^GeneratedFirst.Length];
        var first = least[generatedFirst];
        var second = least[shape + LinqFirst];
        if (first[0] > second[1])
        {
            yield return shape + "cold " + first[0] + "/" + second[1];
        }

        if (first[2] != 0)
        {
            yield return shape + "steady " + first[2] + "/" + first[3];
        }

        if (first[4] > first[5])
        {
            yield return shape + "throwing " + first[4] + "/" + first[5];
        }
    }

    private static (string Source, int Rows) Source()
    {
        var names = new List<string>();
        var rows = new List<string> { Measure };
        var shapes =
            from list in new[] { false, true }
            from declared in new[] { "struct", "sealed class" }
            from chain in Chains
            from order in new[] { GeneratedFirst, LinqFirst }
            select (list, declared, chain, order);
        foreach (var (list, declared, chain, order) in shapes)
        {
            rows.Add(Row(names.Count, list, declared, (chain.Fluent, chain.Static), order == GeneratedFirst));
            names.Add((list ? "list " : "array ") + declared + " " + chain.Name + " " + order);
        }

        return (SegmentedRowProcesses.Program(names, rows), names.Count);
    }

    private static string Row(
        int index,
        bool list,
        string declared,
        (string Fluent, string Static) chain,
        bool generatedFirst)
    {
        var (g, l) = ("G" + index, "L" + index);
        var first = generatedFirst
            ? "        var first = Cost.Of(generated);\n        var firstLinq = Cost.Of(linq);\n"
            : "        var firstLinq = Cost.Of(linq);\n        var first = Cost.Of(generated);\n";
        return declared + " " + g + " { }\n" + declared + " " + l + " { }\n\n"
            + "static class Row" + index + "\n{\n"
            + "    static int Gen" + Parameters(list) + " => items" + chain.Fluent + ";\n\n"
            + "    static int Lin" + Parameters(list) + " => " + chain.Static + ";\n\n"
            + Side("Generated", "Gen", list, g) + Side("Linq", "Lin", list, l)
            + "    public static void Run(string name, bool print)\n    {\n"
            + "        var generated = Generated(false);\n"
            + "        var linq = Linq(false);\n"
            + first
            + "        var steady = Least.Of(generated);\n"
            + "        var steadyLinq = Least.Of(linq);\n"
            + "        var thrown = Least.Of(Least.Caught(Generated(true)));\n"
            + "        var thrownLinq = Least.Of(Least.Caught(Linq(true)));\n"
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, steady, steadyLinq,"
            + " thrown, thrownLinq));\n    }\n}\n";
    }

    private static string Parameters(bool list) => "<T>(" + (list ? "List<T>" : "T[]")
        + " items, Func<T, T> f, Func<T, bool> p, Func<T, int, bool> x, Func<T, int, T> y)";

    private static string Side(string name, string method, bool list, string type)
    {
        var items = list ? "new List<" + type + ">(new " + type + "[3])" : "new " + type + "[3]";
        return "    static Action " + name + "(bool throwing)\n    {\n"
            + "        var items = " + items + ";\n"
            + "        Func<" + type + ", " + type + "> f = v => v;\n"
            + "        Func<" + type + ", bool> p = v => true;\n"
            + "        Func<" + type + ", int, bool> x = throwing\n"
            + "            ? (v, i) => throw new InvalidOperationException()\n            : (v, i) => i > 0;\n"
            + "        Func<" + type + ", int, " + type + "> y = throwing\n"
            + "            ? (v, i) => throw new InvalidOperationException()\n            : (v, i) => v;\n"
            + "        return () => _ = " + method + "(items, f, p, x, y);\n    }\n\n";
    }
}
