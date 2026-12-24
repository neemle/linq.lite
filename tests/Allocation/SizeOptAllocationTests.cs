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
        var raise = false;
        Func<int, bool> p = x => x % 3 != 0;
        Func<int, int> f = x => raise && x == 30 ? throw new InvalidOperationException() : x + 1;
        Func<int, string> g = x => raise && x == 30 ? throw new InvalidOperationException() : "s";
        foreach (var raising in new[] { false, true })
        {
            raise = raising;
            var name = raising ? "raising " : "answering ";
        ROWS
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
    ];

    private static readonly (string Fluent, string Static)[] Wrappers =
    [
        ("@.Append(1)", "Enumerable.Append(@, 1)"),
        ("@.Prepend(1)", "Enumerable.Prepend(@, 1)"),
        ("@.Concat(array)", "Enumerable.Concat(@, array)"),
        ("@.Concat(list)", "Enumerable.Concat(@, list)"),
    ];

    private static readonly string[] Free = ["Count", "Any", "First", "Last", "ElementAt", "Single"];

    private static readonly string[] Copied = ["ToArray", "ToList"];

    [Fact]
    public void ACompactChainAllocatesNothingOfItsOwnAndNoMoreThanSystemLinqAlsoWhenItRaises()
    {
        var result = AllocationConsumer.Run(
            Program.Replace("ROWS", string.Join("\n", Rows())),
            "-p:Configuration=Release", "-p:UseSizeOptimizedLinq=true");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("size-optimised True", lines[0].Trim());
        Assert.Equal(1 + (2 * Rows().Count()), lines.Length);
        foreach (var row in lines.Skip(1).Select(line => line.Trim().Split('|')))
        {
            var bytes = long.Parse(row[1], CultureInfo.InvariantCulture);
            Assert.True(bytes <= long.Parse(row[2], CultureInfo.InvariantCulture), string.Join(' ', row));
            var free = row[0].StartsWith("answering", StringComparison.Ordinal)
                && !Copied.Append("Single").Any(name => row[0].EndsWith(name, StringComparison.Ordinal));
            Assert.True(!free || bytes == 0, string.Join(' ', row));
        }
    }

    private static IEnumerable<string> Rows() =>
        from root in new[] { "array", "list" }
        from chain in Chains.Concat(Wrappers)
        from terminal in Wrappers.Contains(chain) ? ["Count", "Sum", "ToList"] : Free.Concat(Copied)
        let argument = terminal == "ElementAt" ? "20" : string.Empty
        let fluent = chain.Fluent.Replace("@", root) + "." + terminal + "(" + argument + ")"
        let written = "Enumerable." + terminal + "(" + chain.Static.Replace("@", root)
            + (argument.Length > 0 ? ", " + argument : string.Empty) + ")"
        select $"    Cost.Compare(name + \"{fluent} {terminal}\", () => _ = {fluent}, () => _ = {written});";
}
