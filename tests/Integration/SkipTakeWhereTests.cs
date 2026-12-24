using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// Skip and Take over the where states, merged over the result, with the lambdas of each chain traced: chains of
// Skip (K), Take (T), Select (S) and Where (W) over an array and a list, run for every pair of counts of the corpus.
public sealed class SkipTakeWhereTests
{
    private static readonly string[] Partitioned =
        ["WK", "WT", "WKK", "WKT", "WTK", "WTT", "WSK", "WST", "WSKT", "WSTK", "WWKTKT"];

    // A later Where enumerates the skip-take: every answer over it pulls element by element up to the limit.
    private static readonly string[] Filtered = ["WKW", "WTW", "WSKW", "WSTWS", "WKTWW", "WSKTWSW"];

    // A count over an enumerable where state, and a second count behind a Where: two partitions, each with counters.
    private static readonly string[] Grouped =
        ["SWK", "SWT", "WSWK", "KWK", "KWT", "TWK", "TWT", "SKWT", "WKWK", "WKWT", "WTWK", "WTWT", "WKWSK"];

    // A Select over a skip-take stays glued to it: a later count narrows the skip-take below the selector.
    private static readonly string[] Glued =
        ["WKS", "WTS", "WKSS", "WKSK", "WKST", "WSKS", "WKSW", "WTSWK", "WKSKS"];

    // Generic call sites, with a reference and a value element, over both roots and a where-select source.
    private const string Generic = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        string[] words = { "a", "bb", "ccc", "dd", "e" };
        long[] longs = { 5, 6, 7, 8, 9 };

        foreach (var first in new[] { -1, 0, 1, 2, 5, int.MaxValue })
        {
            foreach (var second in new[] { 0, 1, 2, int.MaxValue })
            {
                var of = first + " " + second;
                G.Array(of, words, first, second, x => x.Length > 1, x => x + "!", "ccc");
                G.Array(of, longs, first, second, x => x > 5, x => x + 1, 8L);
                G.List(of, new List<string>(words), first, second, x => x.Length > 1, x => x + "!", "ccc");
                G.List(of, new List<long>(longs), first, second, x => x > 5, x => x + 1, 8L);
            }
        }

        string[] manyWords =
        {
            "a", "bb", "ccc", "dd", "e", "ffff", "g", "hh", "iii",
            "j", "kk", "lll", "mmmm", "n", "oo", "ppp", "q",
        };
        long[] manyLongs = { 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21 };

        foreach (var first in new[] { 1, 3, 8, 15 })
        {
            foreach (var second in new[] { 1, 3, 7 })
            {
                var of = "long " + first + " " + second;
                G.Array(of, manyWords, first, second, x => x.Length > 1, x => x + "!", "ccc");
                G.Array(of, manyLongs, first, second, x => x > 5, x => x + 1, 8L);
                G.List(of, new List<string>(manyWords), first, second, x => x.Length > 1, x => x + "!", "ccc");
                G.List(of, new List<long>(manyLongs), first, second, x => x > 5, x => x + 1, 8L);
            }
        }

        static class G
        {
            public static void Array<T>(string of, T[] a, int f, int s, Func<T, bool> p, Func<T, T> m, T value)
            {
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Count());
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Take(s).Any());
                Out.Write(of, () => a.Where(x => p(x)).Take(s).Skip(f).First());
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Take(s).LastOrDefault());
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Take(s).ElementAt(1));
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Take(s).Contains(value));
                Out.Write(of, () => string.Join(",", a.Where(x => p(x)).Skip(f).Take(s).ToArray()));
                Out.Write(of, () => string.Join(",", a.Where(x => p(x)).Select(x => m(x)).Skip(f).Take(s).ToList()));
                Out.Write(of, () => a.Where(x => p(x)).Select(x => m(x)).Skip(f).ElementAtOrDefault(1));
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Take(s).Where(x => p(x)).Count());
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Select(x => m(x)).Take(s).ElementAt(1));
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Select(x => m(x)).Take(s).Contains(value));
            }

            public static void List<T>(string of, List<T> a, int f, int s, Func<T, bool> p, Func<T, T> m, T value)
            {
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Count());
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Take(s).First());
                Out.Write(of, () => a.Where(x => p(x)).Take(s).Skip(f).Last());
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Take(s).Single(x => p(x)));
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Take(s).Contains(value));
                Out.Write(of, () => string.Join(",", a.Where(x => p(x)).Skip(f).Take(s).ToList()));
                Out.Write(of, () => a.Where(x => p(x)).Select(x => m(x)).Skip(f).Take(s).FirstOrDefault());
                Out.Write(of, () => a.Where(x => p(x)).Select(x => m(x)).Take(s).Skip(f).Aggregate((x, y) => y));
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Select(x => m(x)).ElementAtOrDefault(1));
                Out.Write(of, () => a.Where(x => p(x)).Take(s).Select(x => m(x)).Skip(f).Contains(value));
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Take(s).Aggregate(0, (n, x) => n + 1));
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Aggregate("", (t, x) => t + x, t => t.Length));
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Select(x => m(x)).Aggregate("", (t, x) => t + x));
                Out.Write(of, () => a.Where(x => p(x)).Skip(f).Select(x => m(x)).Take(s)
                    .Aggregate(0, (n, x) => n + 1, n => n * 2));
            }
        }

        static class Out
        {
            public static void Write<R>(string of, Func<R> go)
            {
                try { Console.WriteLine(of + " " + go()); }
                catch (Exception e)
                {
                    Console.WriteLine(of + " " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName);
                }
            }
        }
        """;

    public static TheoryData<TerminalKind> Terminals => [.. Enum.GetValues<TerminalKind>()];

    [Theory]
    [MemberData(nameof(Terminals))]
    public void SkipAndTakeOverAWhereStateGiveWhatSystemLinqGivesForEveryPairOfCounts(TerminalKind kind) =>
        AssertSameForEveryPair(kind, Partitioned);

    [Theory]
    [MemberData(nameof(Terminals))]
    public void AWhereAfterASkipTakeRunsItsLambdasAsSystemLinqDoesForEveryPairOfCounts(TerminalKind kind) =>
        AssertSameForEveryPair(kind, Filtered);

    [Theory]
    [MemberData(nameof(Terminals))]
    public void ACountOverAnEnumerableWhereStateGivesWhatSystemLinqGivesForEveryPairOfCounts(TerminalKind kind) =>
        AssertSameForEveryPair(kind, Grouped);

    [Theory]
    [MemberData(nameof(Terminals))]
    public void ASelectOverASkipTakeAndTheLinksBehindItGiveWhatSystemLinqGivesForEveryPairOfCounts(
        TerminalKind kind) => AssertSameForEveryPair(kind, Glued);

    [Fact]
    public void AGenericSiteOverASkipTakeGivesWhatSystemLinqGives()
    {
        var result = Parity.Intercepted(Generic);

        // Every link and terminal of the twenty-six statements, the terminals called on a skip-take among them.
        Assert.Equal(109, Parity.InterceptorCount(result));
    }

    private static void AssertSameForEveryPair(TerminalKind kind, string[] chains)
    {
        var result = Parity.Intercepted(WindowPrograms.Source(kind, chains));

        var arguments = result.Output.Split('\n').Length;
        Assert.True(arguments > 1000, "the program printed " + arguments + " lines");
        Assert.Equal(
            WindowPrograms.Calls(kind) * WindowPrograms.Sites(chains).Sum(site => site.Chain.Length + 1),
            Parity.InterceptorCount(result));
    }
}
