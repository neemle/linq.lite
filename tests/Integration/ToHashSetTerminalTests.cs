using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToHashSetTerminalTests
{
    private static readonly string[] Terminals =
    [
        "ToHashSet()",
        "ToHashSet(T.C)",
        "ToHashSet((IEqualityComparer<int>?)null)",
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EverySetHoldsItsElementsCapacityAndComparerCallsAsSystemLinqBuildsThem(bool overList)
    {
        var sites = (from chain in TracedSites.Chains
                     from terminal in Terminals
                     select chain + "." + terminal).ToArray();

        var result = Parity.Intercepted(TracedSites.Source(overList, sites));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => Parity.Links("a" + site)), Parity.InterceptorCount(result));
    }

    [Fact]
    public void SetsOfGenericAndReferenceElementsComeFromGenericAndClosedSites()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var words = new[] { "b", "A", "a", "b", "c" };
            var list = new List<string>(words);
            Show(words.Where(x => x != "c").ToHashSet(StringComparer.OrdinalIgnoreCase));
            Show(list.Select(x => x + "!").ToHashSet());
            Show(list.Skip(1).ToHashSet(StringComparer.Ordinal));
            Show(words.Take(2).Append("A").ToHashSet());
            Run(words, x => x != "c", x => x.ToUpperInvariant(), StringComparer.OrdinalIgnoreCase);
            Run(new[] { 1, 2, 2, 3 }, x => x > 1, x => x * 2, null);

            static void Run<T>(T[] source, Func<T, bool> where, Func<T, T> select, IEqualityComparer<T>? comparer)
            {
                var list = new List<T>(source);
                Show(source.Where(where).ToHashSet());
                Show(source.Where(where).ToHashSet(comparer));
                Show(source.Select(select).ToHashSet(comparer));
                Show(list.Where(where).Select(select).ToHashSet(comparer));
                Show(list.Skip(1).ToHashSet(comparer));
            }

            static void Show<TElement>(HashSet<TElement> set) =>
                Console.WriteLine(string.Join(",", set) + " " + set.Count + " " + set.EnsureCapacity(0));
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }
}
