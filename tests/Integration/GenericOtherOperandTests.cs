using Xunit;

namespace LinqLite.Integration.Tests;

// A generic site whose Concat operand is an IEnumerable<T>: the carrier holds it as that, whatever the object is.
public sealed class GenericOtherOperandTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] ints = { 1, 2 };
        string[] words = { "a", "b" };
        Console.WriteLine(Sites.Count(ints, new List<int> { 3 }));
        Console.WriteLine(Sites.Count(ints, new HashSet<int> { 3, 4 }));
        Console.WriteLine(Sites.Count(ints, Sites.Walked(5, 6, 7)));
        Console.WriteLine(Sites.Count(ints, new[] { 8 }));
        Console.WriteLine(Sites.Count(words, new List<string> { "c" }));
        Console.WriteLine(Sites.Count(words, Sites.Walked("d", "e")));
        Console.WriteLine(string.Join(",", Sites.Listed(ints, new List<int> { 3 })));
        Console.WriteLine(string.Join(",", Sites.Listed(ints, new HashSet<int> { 3, 4 })));
        Console.WriteLine(string.Join(",", Sites.Listed(ints, Sites.Walked(5, 6, 7))));
        Console.WriteLine(string.Join(",", Sites.Listed(words, new Queue<string>(words))));
        Console.WriteLine(Sites.CountOfList(new List<int>(ints), new List<int> { 3 }));
        Console.WriteLine(Sites.CountOfList(new List<string>(words), Sites.Walked("d")));
        Console.WriteLine(string.Join(",", Sites.ListedOfList(new List<int>(ints), new HashSet<int> { 9 })));

        static class Sites
        {
            public static int Count<T>(T[] a, IEnumerable<T> b) => a.Concat(b).Count();

            public static List<T> Listed<T>(T[] a, IEnumerable<T> b) => a.Concat(b).ToList();

            public static int CountOfList<T>(List<T> a, IEnumerable<T> b) => a.Concat(b).Count();

            public static List<T> ListedOfList<T>(List<T> a, IEnumerable<T> b) => a.Concat(b).ToList();

            public static IEnumerable<T> Walked<T>(params T[] items)
            {
                foreach (var item in items)
                {
                    yield return item;
                }
            }
        }
        """;

    [Fact]
    public void TheGeneratedCodeCompiles() => Assert.Empty(Harness.Build(Program, generatorsOn: true));

    [Fact]
    public void AnOperandOfAnyRunTimeTypeAnswersAsSystemLinq() =>
        ContinuedTerminalRun.Intercepted(Program, "Concat.Count", "Concat.ToList", "Concat.Count", "Concat.ToList");
}
