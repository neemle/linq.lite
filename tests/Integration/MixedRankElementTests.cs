using Xunit;

namespace LinqLite.Integration.Tests;

// The array of an element that is an array writes its own rank first, int[][,] over int[,], wherever it is written.
public sealed class MixedRankElementTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[][,] a = { new int[1, 1], new int[2, 2] };
        var l = new List<int[,]>(a);
        int[][,][] deep = { new int[1, 1][] };
        Console.WriteLine(a.SequenceEqual(a));
        Console.WriteLine(a.SequenceEqual(l));
        Console.WriteLine(l.SequenceEqual(a));
        Console.WriteLine(l.SequenceEqual(l));
        Console.WriteLine(deep.SequenceEqual(deep));
        Console.WriteLine(a.ToArray().GetType());
        Console.WriteLine(a.Concat(a).ToArray().GetType());
        Console.WriteLine(a.Select(x => x).ToArray().GetType());
        Console.WriteLine(l.Concat(a).ToList().Count);
        Run.Elements(a, 1);
        Run.Elements(deep, "x");
        Run.Arrays(a, 1);

        static class Run
        {
            public static void Elements<T, K>(T[] a, K key)
            {
                Console.WriteLine(a.SequenceEqual(a));
                Console.WriteLine(a.ToArray().GetType());
                Console.WriteLine(a.Concat(a).ToArray().GetType());
                Console.WriteLine(a.Select(x => key).ToArray().GetType());
                Console.WriteLine(a.Select(x => x).Concat(a).ToArray().GetType());
            }

            public static void Arrays<T, K>(T[][,] a, K key)
            {
                Console.WriteLine(a.SequenceEqual(a));
                Console.WriteLine(a.Concat(a).ToArray().GetType());
                Console.WriteLine(a.Concat(a).Select(x => key).ToArray().GetType());
                Console.WriteLine(a.Select(x => x).Concat(a).ToList().Count);
            }
        }
        """;

    private const string Grids = """
        int[][,] grids = { new int[2, 2], new int[1, 1] };
        var byLength = Comparer<int[,]>.Create((x, y) => x.Length - y.Length);

        """;

    private static readonly string[] SortedAndGrouped =
    [
        "grids.OrderBy(g => g.Length).ToArray()",
        "grids.OrderBy(g => g.Length).ThenBy(g => g.Rank).ToList()",
        "grids.Where(g => g.Length > 0).OrderByDescending(g => g.Length).ToArray()",
        "grids.OrderBy(g => g.Length).Where(g => g.Length > 1).ToArray()",
        "grids.OrderBy(g => g.Length).Select(g => g).ToArray()",
        "grids.OrderBy(g => g.Length).Skip(1).ToArray()",
        "grids.OrderBy(g => g.Length).First()",
        "new List<int[,]>(grids).OrderBy(g => g.Length).ToList()",
        "a.OrderBy(x => grids[x % 2], byLength).ToArray()",
        "grids.GroupBy(g => g.Length).Count()",
        "grids.GroupBy(g => g.Length).ToArray()",
        "grids.GroupBy(g => g.Length, (key, all) => all.Count()).ToList()",
        "a.GroupBy(x => x % 2, x => grids[x % 2]).ToList()",
    ];

    [Fact]
    public void AnElementThatIsAnArrayOfAnotherRankCompilesAndAnswersAsSystemLinqDoes() =>
        Parity.Intercepted(Program, left:
        [
            "Concat.Select.ToArray LinkOutsideUnitTable", "Select.Concat.ToArray LinkOutsideUnitTable",
            "Select.Concat.ToList LinkOutsideUnitTable", "ToArray LinkOutsideUnitTable", "ToArray LinkOutsideUnitTable",
        ]);

    [Fact]
    public void SequenceEqualOverRectangularElementsIsIntercepted() =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(
                ["grids.SequenceEqual(grids)", "new List<int[,]>(grids).SequenceEqual(grids)"],
                "int[][,] grids = { new int[1, 1] };\n"),
            "SequenceEqual");

    [Fact]
    public void SortingAndGroupingOverRectangularElementsAreIntercepted() =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(SortedAndGrouped, Grids), "By");
}
