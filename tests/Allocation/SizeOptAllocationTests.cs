using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// Under the size-optimised System.Linq: a chain against the same calls written as static ones, which stay System.Linq.
public sealed class SizeOptAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine("size-optimised " + (AppContext.TryGetSwitch(
            "System.Linq.Enumerable.IsSizeOptimized", out var on) && on));
        int[] array = [.. Enumerable.Range(1, 40)];
        List<int> list = [.. array];
        HashSet<int> set = [.. array];
        Queue<int> queue = new(array);
        System.Collections.ObjectModel.ReadOnlyCollection<int> ruled = new(list);
        Derived subclass = new(array);
        var raise = false;
        Func<int, bool> p = x => x % 3 != 0;
        Func<int, int> f = x => raise && x == 30 ? throw new InvalidOperationException() : x + 1;
        Func<int, string> g = x => raise && x == 30 ? throw new InvalidOperationException() : "s";
        string[] words = [.. array.Select(x => "w" + x)];
        Func<string, string> h = x => raise && x == "w30" ? throw new InvalidOperationException() : x;
        foreach (var raising in new[] { false, true })
        {
            raise = raising;
            var name = raising ? "raising " : "answering ";
        ROWS
        }

        sealed class Derived(IEnumerable<int> items) : List<int>(items);

        static class Open
        {
        OPEN
        }

        static class Cost
        {
            public static void Compare(string name, Action generated, Action linq) =>
                Console.WriteLine(name + "|" + Of(generated) + "|" + Of(linq));

            private static long Of(Action go)
            {
                var least = long.MaxValue;
                for (var round = 0; round < 60; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    try { go(); }
                    catch (InvalidOperationException) { }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 30 && bytes < least) least = bytes;
                }

                return least;
            }
        }
        """;

    private static readonly (string Fluent, string Static)[] Chains =
    [
        ("@.Where(p)", "Enumerable.Where(@, p)"),
        ("@.Select(f)", "Enumerable.Select(@, f)"),
        ("@.Where(p).Select(f)", "Enumerable.Select(Enumerable.Where(@, p), f)"),
        ("@.Select(f).Where(p)", "Enumerable.Where(Enumerable.Select(@, f), p)"),
        ("@.Select(f).Select(f)", "Enumerable.Select(Enumerable.Select(@, f), f)"),
        ("@.Select(f).Select(g)", "Enumerable.Select(Enumerable.Select(@, f), g)"),
        ("@.Skip(2)", "Enumerable.Skip(@, 2)"),
        ("@.Skip(2).Select(g)", "Enumerable.Select(Enumerable.Skip(@, 2), g)"),
        ("@.Where(p).Take(22)", "Enumerable.Take(Enumerable.Where(@, p), 22)"),
        ("@.Take(1..30)", "Enumerable.Take(@, 1..30)"),
    ];

    // Windows of two or three elements, where the capacity a list starts with shows in its bytes.
    private static readonly (string Fluent, string Static)[] SmallWindows =
    [
        ("@.Take(1..3)", "Enumerable.Take(@, 1..3)"),
        ("@.Take(^3..)", "Enumerable.Take(@, ^3..)"),
    ];

    private static readonly (string Fluent, string Static)[] Wrappers =
    [
        ("@.Append(1)", "Enumerable.Append(@, 1)"),
        ("@.Prepend(1)", "Enumerable.Prepend(@, 1)"),
        ("@.Concat(array)", "Enumerable.Concat(@, array)"),
        ("@.Concat(list)", "Enumerable.Concat(@, list)"),
    ];

    private static readonly string[] Free = ["Count", "Any", "First", "Last", "ElementAt", "Single"];

    // Over a collection that is no list: the bare terminals, and each link the compact library builds as the default.
    private static readonly (string Fluent, string Static)[] OverCollection =
    [
        ("@", "@"),
        ("@.Where(p)", "Enumerable.Where(@, p)"),
        ("@.Select(f)", "Enumerable.Select(@, f)"),
        ("@.Where(p).Select(f)", "Enumerable.Select(Enumerable.Where(@, p), f)"),
        ("@.Select(f).Where(p)", "Enumerable.Where(Enumerable.Select(@, f), p)"),
        ("@.Select(f).Select(f)", "Enumerable.Select(Enumerable.Select(@, f), f)"),
        ("@.Select(f).Select(g)", "Enumerable.Select(Enumerable.Select(@, f), g)"),
        ("@.Skip(2)", "Enumerable.Skip(@, 2)"),
    ];

    private static readonly string[] Walked = ["Count", "Any", "First", "Last", "ElementAt"];

    private const int OpenSelects = 6;

    private static readonly string[] OpenEnds = ["Last", "ElementAt"];

    private static readonly string[] Copied = ["ToArray", "ToList"];

    private static readonly string[] Added = ["Count", "Sum", "Any", "First", "Last", "ElementAt", "ToArray", "ToList"];

    [Fact]
    public void ACompactChainAllocatesNothingOfItsOwnAndNoMoreThanSystemLinqAlsoWhenItRaises()
    {
        var result = AllocationConsumer.Run(
            Program.Replace("ROWS", string.Join("\n", AllRows().Select(row => row.Line)))
                .Replace("OPEN", string.Join("\n", OpenMethods())),
            "-p:Configuration=Release", "-p:UseSizeOptimizedLinq=true");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("size-optimised True", lines[0].Trim());
        Assert.Equal(1 + (2 * AllRows().Count()), lines.Length);
        // Each row left to System.Linq has a Take that the report refuses, and no other chain has one.
        Assert.Equal(Rows().Concat(SmallRows()).Count(row => row.Links == 0),
            result.ErrorLog.Split("\"Refused [LinkOutsideUnitTable] Take.").Length - 1);
        // The fluent side of every other row, and each open method's Selects and terminal.
        Assert.Equal(AllRows().Sum(row => row.Links) + (OpenEnds.Length * (OpenSelects + 1)),
            Parity.InterceptorCount(result.GeneratedFiles));
        foreach (var row in lines.Skip(1).Select(line => line.Trim().Split('|')))
        {
            var bytes = long.Parse(row[1], CultureInfo.InvariantCulture);
            Assert.True(bytes <= long.Parse(row[2], CultureInfo.InvariantCulture), string.Join(' ', row));
            var free = row[0].StartsWith("answering", StringComparison.Ordinal)
                && !row[0].Contains("subclass", StringComparison.Ordinal)
                && !row[0].Contains("Range(", StringComparison.Ordinal)
                && !Copied.Append("Single").Any(name => row[0].EndsWith(name, StringComparison.Ordinal));
            Assert.True(!free || bytes == 0, string.Join(' ', row));
        }
    }

    [Fact]
    public void AChainOrABareTerminalOverACollectionAllocatesNoMoreThanSystemLinq()
    {
        var result = AllocationConsumer.Run(
            Program.Replace("ROWS", string.Join("\n", CollectionRows().Select(row => row.Line)))
                .Replace("OPEN", string.Empty),
            "-p:Configuration=Release", "-p:UseSizeOptimizedLinq=true");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("size-optimised True", lines[0].Trim());
        Assert.Equal(1 + (2 * CollectionRows().Count()), lines.Length);
        // Every row but set.Single(), which the report says is left to System.Linq.
        Assert.Contains("Refused [LinkOutsideUnitTable] Single at link Single", result.ErrorLog);
        Assert.Equal(CollectionRows().Sum(row => row.Links) - 1, Parity.InterceptorCount(result.GeneratedFiles));
        foreach (var row in lines.Skip(1).Select(line => line.Trim().Split('|')))
        {
            var bytes = long.Parse(row[1], CultureInfo.InvariantCulture);
            Assert.True(bytes <= long.Parse(row[2], CultureInfo.InvariantCulture), string.Join(' ', row));
            var free = row[0].StartsWith("answering", StringComparison.Ordinal)
                && !row[0].Contains("Skip", StringComparison.Ordinal)
                && !row[0].Contains("ruled", StringComparison.Ordinal)
                && Walked.Any(name => row[0].EndsWith(" " + name, StringComparison.Ordinal));
            Assert.True(!free || bytes == 0, string.Join(' ', row));
        }
    }

    // Later calls over a Range or a Repeat, whose links the compact library builds as classes of their own.
    [Fact]
    public void AChainOverAGeneratedRootAllocatesNoMoreThanSystemLinq()
    {
        var rows = GeneratedRows().ToList();
        var result = AllocationConsumer.Run(
            Program.Replace("ROWS", string.Join("\n", rows.Select(row => row.Line))).Replace("OPEN", string.Empty),
            "-p:Configuration=Release", "-p:UseSizeOptimizedLinq=true");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("size-optimised True", lines[0].Trim());
        Assert.Equal(1 + (2 * rows.Count), lines.Length);
        // Every call of every row is generated, the root's included; the static twins stay System.Linq.
        Assert.Equal(rows.Sum(row => row.Links), Parity.InterceptorCount(result.GeneratedFiles));
        var over = lines.Skip(1).Select(line => line.Trim().Split('|'))
            .Where(row => long.Parse(row[1], CultureInfo.InvariantCulture)
                > long.Parse(row[2], CultureInfo.InvariantCulture))
            .Select(row => string.Join(' ', row));
        Assert.Empty(over);
    }

    private static IEnumerable<(string Line, int Links)> GeneratedRows() =>
        from root in new[] { "Enumerable.Range(1, 40)", "Enumerable.Repeat(7, 40)" }
        from chain in Chains.Where(chain => !chain.Fluent.Contains("..", StringComparison.Ordinal))
            .Concat(Wrappers).Prepend((Fluent: "@", Static: "@"))
        from terminal in chain.Fluent == "@" ? Free.Append("ToArray<int>").Append("ToList") : Free.Concat(Copied)
        select (Row(root, chain, terminal).Line, Parity.Links(chain.Fluent.Replace("@", root)) + 1);

    // The first call of a site, each side measured in a run where it goes before the other.
    [Fact]
    public void TheFirstCallOfACompactChainAllocatesNoMoreThanSystemLinq()
    {
        var rows = AllRows().Concat(CollectionRows()).ToList();
        var generated = FirstCalls(rows, linqFirst: false);
        var linq = FirstCalls(rows, linqFirst: true);

        Assert.Equal(rows.Count, generated.Count);
        Assert.Equal(generated.Select(row => row.Name), linq.Select(row => row.Name));
        var over = generated.Zip(linq)
            .Where(pair => pair.First.Generated > pair.Second.Linq)
            .Select(pair => $"{pair.First.Name}: {pair.First.Generated} > {pair.Second.Linq}");
        Assert.Empty(over);
    }

    private static List<(string Name, long Generated, long Linq)> FirstCalls(
        List<(string Line, int Links)> rows,
        bool linqFirst)
    {
        const string Least = "if (round >= 30 && bytes < least) least = bytes;";
        const string Both = "Console.WriteLine(name + \"|\" + Of(generated) + \"|\" + Of(linq));";
        const string Swapped = "Console.WriteLine(name + \"|\" + Of(linq) + \"|\" + Of(generated));";
        var (ours, theirs) = linqFirst ? (2, 1) : (1, 2);
        var program = Program.Replace("ROWS", string.Join("\n", rows.Select(row => row.Line)))
            .Replace("OPEN", string.Join("\n", OpenMethods()))
            .Replace(Least, "if (round == 0) least = bytes;");
        Assert.Contains(Both, program);
        var result = AllocationConsumer.Run(
            linqFirst ? program.Replace(Both, Swapped) : program,
            "-p:Configuration=Release", "-p:UseSizeOptimizedLinq=true");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("size-optimised True", lines[0].Trim());
        return lines.Skip(1).Select(line => line.Trim().Split('|'))
            .Where(row => row[0].StartsWith("answering", StringComparison.Ordinal))
            .Select(row => (row[0], long.Parse(row[ours], CultureInfo.InvariantCulture),
                long.Parse(row[theirs], CultureInfo.InvariantCulture)))
            .ToList();
    }

    private static IEnumerable<(string Line, int Links)> CollectionRows() =>
        from root in new[] { "set", "queue", "ruled" }
        from chain in OverCollection
        from terminal in chain.Fluent == "@" ? Free.Append("ToArray<int>").Append("ToList") : Free.Concat(Copied)
        select Row(root, chain, terminal);

    // A generic method with a run of Selects the build cannot tell a value type from: once open, once written out.
    private static IEnumerable<string> OpenMethods() =>
        from terminal in OpenEnds
        from body in new[]
        {
            ("Fluent", "a" + string.Concat(Enumerable.Repeat(".Select(f)", OpenSelects)) + "." + terminal + "("),
            ("Static", "Enumerable." + terminal + "("
                + string.Concat(Enumerable.Repeat("Enumerable.Select(", OpenSelects)) + "a"
                + string.Concat(Enumerable.Repeat(", f)", OpenSelects))),
        }
        let written = body.Item1 == "Static"
        let index = terminal == "ElementAt" ? (written ? ", 20)" : "20)") : ")"
        select $"    public static T {body.Item1}{terminal}<T>(T[] a, Func<T, T> f) => {body.Item2}{index};";

    private static IEnumerable<(string Line, int Links)> SmallRows() =>
        from root in new[] { "array", "list", "subclass", "Enumerable.Range(1, 40)" }
        from chain in SmallWindows
        from terminal in Copied.Append("Count")
        select Row(root, chain, terminal);

    private static IEnumerable<(string Line, int Links)> AllRows() => Rows().Concat(SmallRows()).Concat(
        from terminal in OpenEnds
        from argument in new[] { "array, f", "words, h" }
        select ($"    Cost.Compare(name + \"{argument} {terminal}\", () => _ = Open.Fluent{terminal}({argument}), "
            + $"() => _ = Open.Static{terminal}({argument}));", 0));

    private static IEnumerable<(string Line, int Links)> Rows() =>
        from root in new[] { "array", "list", "subclass" }
        from chain in Chains.Concat(Wrappers)
        from terminal in Wrappers.Contains(chain) ? Added : Free.Concat(Copied)
        select Row(root, chain, terminal);

    private static (string Line, int Links) Row(string root, (string Fluent, string Static) chain, string terminal)
    {
        var argument = terminal == "ElementAt" ? "20" : string.Empty;
        var fluent = chain.Fluent.Replace("@", root) + "." + terminal + "(" + argument + ")";
        var written = "Enumerable." + terminal + "(" + chain.Static.Replace("@", root)
            + (argument.Length > 0 ? ", " + argument : string.Empty) + ")";
        // A Range window over the subclass, and any call over Enumerable.Range, stays System.Linq.
        var left = fluent.StartsWith("subclass.Take(", StringComparison.Ordinal)
            || fluent.StartsWith("Enumerable.Range(", StringComparison.Ordinal);
        return ($"    Cost.Compare(name + \"{fluent} {terminal}\", () => _ = {fluent}, () => _ = {written});",
            left ? 0 : Parity.Links(fluent));
    }
}
