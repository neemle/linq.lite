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
        var sites = (from chain in TracedSites.Chains
                     from terminal in Terminals
                     select chain + "." + terminal).ToArray();

        var result = Parity.Intercepted(TracedSites.Source(overList, sites));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => Parity.Links("a" + site)), Parity.InterceptorCount(result));
    }

    [Fact]
    public void BehindASelectAtAGenericSiteTheDictionaryHasTheCapacityAndTheKeysOfSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            foreach (var length in new[] { 0, 1, 2, 5 })
            {
                var numbers = new int[length];
                for (var i = 0; i < length; i++) numbers[i] = i + 1;
                Run(numbers, x => x % 2 != 0, x => x * 10, null);
                Run(numbers, x => x > 1, x => x % 3, null);
            }

            Run(new[] { "a", "bb", "ccc" }, x => x.Length > 1, x => x + "!", StringComparer.OrdinalIgnoreCase);
            Run(new[] { "a", "A" }, x => true, x => x, StringComparer.OrdinalIgnoreCase);
            Run(new[] { "a", null! }, x => true, x => x, null);

            static void Run<T>(T[] source, Func<T, bool> where, Func<T, T> select, IEqualityComparer<T>? comparer)
                where T : notnull
            {
                var list = new List<T>(source);
                Show(() => source.Select(select).ToDictionary(x => x, comparer));
                Show(() => list.Select(select).ToDictionary(x => x, x => x, comparer));
                Show(() => source.Where(where).Select(select).ToDictionary(x => x, comparer));
                Show(() => list.Select(select).Where(where).ToDictionary(x => x));
                Show(() => source.Select(select).Select(select).ToDictionary(x => x.ToString()!, x => x));
                Show(() => list.Where(where).Select(select).Select(select).ToDictionary(x => x, x => 1));
                Show(() => source.Select((x, i) => i % 2 == 0 ? x : select(x)).ToDictionary(x => x, comparer));
                Show(() => list.Where((x, i) => i > 0).Select(select).ToDictionary(x => x, x => 1));
                Show(() => source.Select(select).Where((x, i) => i != 1).ToDictionary(x => x));
            }

            static void Show<TKey, TValue>(Func<Dictionary<TKey, TValue>> make) where TKey : notnull
            {
                try
                {
                    var map = make();
                    Console.WriteLine(string.Join(",", map) + " " + map.Count + " " + map.EnsureCapacity(0));
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName);
                }
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void DictionariesOfKeyValuePairAndTupleElementsHoldWhatSystemLinqPutsInThem()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            foreach (var length in new[] { 0, 1, 2, 5 })
            {
                var pairs = new KeyValuePair<string, int>[length];
                for (var i = 0; i < length; i++) pairs[i] = new KeyValuePair<string, int>("k" + i, i);
                var pairList = new List<KeyValuePair<string, int>>(pairs);
                Show(() => pairs.Where(x => x.Value % 2 == 0).ToDictionary());
                Show(() => pairList.Where(x => x.Value > 0).ToDictionary(StringComparer.OrdinalIgnoreCase));
                Show(() => pairs.Skip(1).ToDictionary());
                Show(() => pairList.Take(3).ToDictionary(StringComparer.OrdinalIgnoreCase));
                Show(() => pairs.Select(x => x).ToDictionary());
                Show(() => pairs.Select(x => (x.Key, x.Value)).ToDictionary());
                Show(() => pairList.Select(x => (Name: x.Key, Age: x.Value)).ToDictionary(StringComparer.Ordinal));
                Show(() => pairs.Skip(1).Select(x => (x.Key, x.Value)).ToDictionary());
                Show(() => pairList.Select(x => (x.Value, x.Key)).ToDictionary());
            }

            var twice = new[] { 1, 2 };
            Show(() => twice.Select(x => (x == 1 ? "a" : "A", x)).ToDictionary(StringComparer.OrdinalIgnoreCase));
            Show(() => twice.Select(x => new KeyValuePair<string, int>("a", x)).ToDictionary());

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
        Assert.Equal(23, Parity.InterceptorCount(result));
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
