using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToDictionaryTerminalTests
{
    private static readonly string[] Terminals =
    [
        "ToDictionary(x => T.K(x))",
        "ToDictionary(x => T.K(x), T.C)",
        "ToDictionary(x => x, x => T.S(x))",
        "ToDictionary(x => T.K(x), x => T.S(x), T.C)",
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryDictionaryHoldsItsPairsCapacityAndCallsItsLambdasAsSystemLinqDoes(bool overList)
    {
        var sites = (from chain in TracedSites.Chains from terminal in Terminals select chain + "." + terminal).ToArray();

        var result = Parity.Intercepted(TracedSites.Source(overList, sites));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => Parity.Links("a" + site)), Parity.InterceptorCount(result));
    }

    [Fact]
    public void NullSelectorsAreRejectedByNameInTheOrderOfTheirParametersAndNullKeysByTheDictionary()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            Func<string, string> none = null!;
            var words = new[] { "bb", "a" };
            var list = new List<string>(words);
            Show(() => words.Where(x => true).ToDictionary(none));
            Show(() => words.Where(x => true).ToDictionary(none, none));
            Show(() => words.Select(x => x).ToDictionary(x => x, none));
            Show(() => list.Skip(2).ToDictionary(none));
            Show(() => Array.Empty<string>().Select(x => x).ToDictionary(none));
            Show(() => words.Where(x => true).ToDictionary(x => (string)null!));
            Show(() => list.Select(x => x).ToDictionary(x => x.Length > 1 ? x : "a"));
            Show(() => words.Where(x => true).ToDictionary(x => x, StringComparer.OrdinalIgnoreCase));
            Show(() => list.Where(x => x.Length > 9).ToDictionary(x => x, x => x.Length));
            Show(() => Generic(words, x => x.Length > 0, x => x.Length));
            Show(() => Generic(words, x => x.Length > 0, x => x));

            static Dictionary<TKey, T> Generic<T, TKey>(T[] values, Func<T, bool> where, Func<T, TKey> key)
                where TKey : notnull => values.Where(where).ToDictionary(key);

            static void Show<TKey, TValue>(Func<Dictionary<TKey, TValue>> make) where TKey : notnull
            {
                try
                {
                    var map = make();
                    Console.WriteLine(string.Join(",", map) + " " + map.Count + " " + map.EnsureCapacity(0));
                }
                catch (ArgumentException e)
                {
                    Console.WriteLine(e.GetType().Name + " " + e.ParamName);
                }
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }
}
