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

    [Fact]
    public void AnElementThatIsAnArrayOfAnotherRankCompilesAndAnswersAsSystemLinqDoes() =>
        Parity.Intercepted(Program);

    [Fact]
    public void SequenceEqualOverRectangularElementsIsIntercepted() =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(
                ["grids.SequenceEqual(grids)", "new List<int[,]>(grids).SequenceEqual(grids)"],
                "int[][,] grids = { new int[1, 1] };\n"),
            "SequenceEqual");
}
