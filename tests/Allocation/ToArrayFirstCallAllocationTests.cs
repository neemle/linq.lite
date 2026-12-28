using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// A row is measured twice, each side first once: whichever call runs first in a process pays the one-time costs the
// runtime shares between element types, so the cold columns compare the generated call that ran first with the
// System.Linq call that ran first, and the later columns compare the calls that followed, in both orders. The bound is
// strict: the generated call allocates at most what the System.Linq call does, the first call included, for chains of
// one to five links, closed and generic, over an array and a list, ending in ToArray, ToList, Count or First.
public sealed class ToArrayFirstCallAllocationTests
{
    private const string GeneratedFirst = "generated-first";

    private const string LinqFirst = "linq-first";

    private static readonly Chain[] Chains =
    [
        new("buffered", ".Where(p)", "Enumerable.Where(items, p)", ["none", "few", "half", "all"], Ending.ToArray),
        new("sized", ".Select(f)", "Enumerable.Select(items, f)", ["all"], Ending.ToArray),
        new(
            "where-select",
            ".Where(p).Select(f)",
            "Enumerable.Select(Enumerable.Where(items, p), f)",
            ["half"],
            Ending.ToArray),
        new(
            "select-where",
            ".Select(f).Where(p)",
            "Enumerable.Where(Enumerable.Select(items, f), p)",
            ["half"],
            Ending.ToArray),
        new(
            "select-select",
            ".Select(f).Select(f)",
            "Enumerable.Select(Enumerable.Select(items, f), f)",
            ["all"],
            Ending.ToArray),
        new(
            "five-links",
            ".Select(f).Where(p).Select(f).Where(p).Select(f)",
            "Enumerable.Select(Enumerable.Where(Enumerable.Select(Enumerable.Where("
            + "Enumerable.Select(items, f), p), f), p), f)",
            ["half"],
            Ending.ToArray),
        new(
            "window",
            ".Skip(1).Take(50)",
            "Enumerable.Take(Enumerable.Skip(items, 1), 50)",
            ["all"],
            Ending.ToArray),
        new(
            "select-window",
            ".Select(f).Skip(1)",
            "Enumerable.Skip(Enumerable.Select(items, f), 1)",
            ["all"],
            Ending.ToArray),
        new(
            "skip-take",
            ".Where(p).Skip(1).Take(int.MaxValue)",
            "Enumerable.Take(Enumerable.Skip(Enumerable.Where(items, p), 1), int.MaxValue)",
            ["half"],
            Ending.ToArray),
        new(
            "iterator-select",
            ".Where(p).Skip(1).Select(f)",
            "Enumerable.Select(Enumerable.Skip(Enumerable.Where(items, p), 1), f)",
            ["half"],
            Ending.ToArray),
        new("to-list", ".Where(p)", "Enumerable.Where(items, p)", ["few", "all"], Ending.ToList),
        new("to-list-select", ".Select(f)", "Enumerable.Select(items, f)", ["all"], Ending.ToList),
        new("count", ".Where(p)", "Enumerable.Where(items, p)", ["half"], Ending.Count),
        new("first", ".Select(f)", "Enumerable.Select(items, f)", ["all"], Ending.First),
    ];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        "-p:ConcurrentGarbageCollection=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        "-p:ConcurrentGarbageCollection=false")]
    public void TheFirstAndTheLaterCallsOfAToArrayChainAllocateNoMoreThanTheSameSystemLinqCalls(
        params string[] properties)
    {
        var (source, rows) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        Assert.Equal(rows * SegmentedRowProcesses.FreshProcesses, lines.Length);
        var least = lines.GroupBy(parts => parts[0]).Select(Least).ToDictionary(row => row.Name);
        Assert.Equal(rows, least.Count);
        var comparison = least.Values
            .Where(row => row.Name.EndsWith(GeneratedFirst, StringComparison.Ordinal))
            .Select(row => Compare(row, least[row.Name[..^GeneratedFirst.Length] + LinqFirst]))
            .ToArray();
        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, comparison.Select(Show)));
        var over = comparison.Where(row => row.Pairs.Any(pair => pair.Generated > pair.Linq)).Select(Show);
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static Counts Least(IEnumerable<string[]> runs) => runs
        .Select(parts => new Counts(parts[0], [.. parts.Skip(1).Select(Bytes)]))
        .Aggregate((least, run) => new Counts(least.Name, [.. least.Values.Zip(run.Values, Math.Min)]));

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static Comparison Compare(Counts generatedFirst, Counts linqFirst) => new(
        generatedFirst.Name[..^GeneratedFirst.Length].Trim(),
        [
            (generatedFirst.Values[0], linqFirst.Values[1]),
            (generatedFirst.Values[2], generatedFirst.Values[3]),
            (generatedFirst.Values[4], generatedFirst.Values[5]),
            (linqFirst.Values[2], linqFirst.Values[3]),
            (linqFirst.Values[4], linqFirst.Values[5]),
        ]);

    private static string Show(Comparison row) => row.Name + " (cold, then the later calls of both orders) "
        + string.Join(' ', row.Pairs.Select(pair => pair.Generated + "/" + pair.Linq));

    private static string Result(Ending ending, string item) => ending switch
    {
        Ending.ToArray => item + "[]",
        Ending.ToList => "List<" + item + ">",
        Ending.Count => "int",
        _ => item,
    };

    private static (string Source, int Rows) Source()
    {
        var names = new List<string>();
        var rows = new List<string>();
        var shapes =
            from reference in new[] { false, true }
            from list in new[] { false, true }
            from generic in new[] { false, true }
            from length in new[] { 1, 100, 100_000, 2_000_000 }
            where length < 2_000_000 || (!reference && !list)
            from chain in Chains
            from kept in chain.Kept
            from order in new[] { GeneratedFirst, LinqFirst }
            select (reference, list, generic, length, chain, kept, order);
        var index = 0;
        foreach (var (reference, list, generic, length, chain, kept, order) in shapes)
        {
            names.Add(string.Join(
                ' ',
                reference ? "class" : "struct",
                list ? "list" : "array",
                generic ? "generic" : "closed",
                length,
                chain.Name,
                kept,
                order));
            rows.Add(Row(index++, new Shape(reference, list, generic, length), chain, kept, order == GeneratedFirst));
        }

        return (SegmentedRowProcesses.Program(names, rows, pooled: true), index);
    }

    private const string Fill = "    static T[] Fill<T>(T[] items, Func<int, T> make)\n    {\n"
        + "        for (var i = 0; i < items.Length; i++) items[i] = make(i);\n"
        + "        return items;\n    }\n\n";

    private static int Limit(string kept, int length) => kept switch
    {
        "none" => 0,
        "few" => Math.Min(3, length),
        "half" => length / 2,
        _ => length,
    };

    private static string Row(int index, Shape shape, Chain chain, string kept, bool generatedFirst)
    {
        var (g, l) = ("G" + index, "L" + index);
        var kind = shape.Reference ? "sealed class " : "struct ";
        return kind + g + " { public int V; }\n" + kind + l + " { public int V; }\n\n"
            + "static class Row" + index + "\n{\n"
            + shape.Maker(g) + shape.Maker(l) + Fill + Methods(shape, chain, g, l)
            + RunMethod(shape, Limit(kept, shape.Length), g, l, generatedFirst) + "}\n";
    }

    private static string Methods(Shape shape, Chain chain, string g, string l)
    {
        var open = shape.Generic ? "<T>" : string.Empty;
        return "    static " + Result(chain.Ending, shape.Item(g)) + " Gen" + open + shape.Parameters(g) + " => items"
            + chain.Fluent + "." + chain.Ending + "();\n\n"
            + "    static " + Result(chain.Ending, shape.Item(l)) + " Lin" + open + shape.Parameters(l)
            + " =>\n        Enumerable." + chain.Ending + "(" + chain.Static + ");\n\n";
    }

    private static string RunMethod(Shape shape, int limit, string g, string l, bool generatedFirst)
    {
        var generatedCall = "() => _ = " + shape.Call("Gen", g) + "(generated, pg, fg)";
        var linqCall = "() => _ = " + shape.Call("Lin", l) + "(linq, pl, fl)";
        var runs = generatedFirst
            ? new[] { ("first", generatedCall), ("firstLinq", linqCall), ("again", generatedCall) }
            : new[] { ("firstLinq", linqCall), ("first", generatedCall), ("again", generatedCall) };
        var measured = string.Concat(
            runs.Select(run => "        var " + run.Item1 + " = Cost.Of(" + run.Item2 + ");\n"));
        return "    public static void Run(string name, bool print)\n    {\n"
            + "        var generated = " + shape.Made(g) + ";\n"
            + "        var linq = " + shape.Made(l) + ";\n"
            + "        Func<" + g + ", bool> pg = x => x.V < " + limit + ";\n"
            + "        Func<" + l + ", bool> pl = x => x.V < " + limit + ";\n"
            + "        Func<" + g + ", " + g + "> fg = x => x;\n"
            + "        Func<" + l + ", " + l + "> fl = x => x;\n"
            + "        try { _ = " + shape.Call("Gen", g) + "(" + shape.Empty(g) + ", pg, fg); }\n"
            + "        catch (InvalidOperationException) { }\n"
            + "        try { _ = " + shape.Call("Lin", l) + "(" + shape.Empty(l) + ", pl, fl); }\n"
            + "        catch (InvalidOperationException) { }\n"
            + measured
            + "        var againLinq = Cost.Of(" + linqCall + ");\n"
            + "        var third = Cost.Of(" + generatedCall + ");\n"
            + "        var thirdLinq = Cost.Of(" + linqCall + ");\n"
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq, third, "
            + "thirdLinq));\n"
            + "    }\n";
    }

    private sealed record Shape(bool Reference, bool List, bool Generic, int Length)
    {
        public string Item(string type) => Generic ? "T" : type;

        public string Call(string name, string type) => name + (Generic ? "<" + type + ">" : string.Empty);

        public string Empty(string type) => List ? "new List<" + type + ">()" : "new " + type + "[0]";

        public string Made(string type) => List
            ? "new List<" + type + ">(Make" + type + "(" + Length + "))"
            : "Make" + type + "(" + Length + ")";

        public string Maker(string type) => "    static " + type + "[] Make" + type + "(int length) =>\n"
            + "        Fill(new " + type + "[length], i => new " + type + " { V = i });\n";

        public string Parameters(string type) => "(" + Root(Item(type)) + " items, Func<" + Item(type)
            + ", bool> p, Func<" + Item(type) + ", " + Item(type) + "> f)";

        private string Root(string type) => List ? "List<" + type + ">" : type + "[]";
    }

    private sealed record Chain(string Name, string Fluent, string Static, string[] Kept, Ending Ending);

    private enum Ending
    {
        ToArray,
        ToList,
        Count,
        First,
    }

    private sealed record Counts(string Name, long[] Values);

    private sealed record Comparison(string Name, (long Generated, long Linq)[] Pairs);
}
