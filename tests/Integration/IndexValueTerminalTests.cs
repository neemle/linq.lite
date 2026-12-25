using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IndexValueTerminalTests
{
    private static readonly string[] Terminals =
    [
        "ElementAt(^0)",
        "ElementAt(^1)",
        "ElementAt(^3)",
        "ElementAtOrDefault(^0)",
        "ElementAtOrDefault(^2)",
        "ElementAtOrDefault(^9)",
        "ElementAt((Index)1)",
        "ElementAtOrDefault(new Index(T.D(), true))",
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryPositionGivenAsAnIndexAnswersAndCallsItsLambdasAsSystemLinq(bool overList)
    {
        var sites = (from chain in TracedSites.Chains
                     from terminal in Terminals.Take(Terminals.Length - 1)
                     select chain + "." + terminal).ToArray();

        var result = Parity.Intercepted(TracedSites.Source(overList, sites));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => Parity.Links("a" + site)), Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("set.Concat(tail)")]
    [InlineData("set.Concat(set)")]
    [InlineData("set.Append(3)")]
    [InlineData("set.Prepend(3)")]
    [InlineData("queue.Concat(tail)")]
    [InlineData("listed.Concat(tail)")]
    [InlineData("derived.Concat(tail)")]
    public void APositionFromTheEndOfAWrappedCollectionIsLeftToSystemLinq(string chain)
    {
        var source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var set = new HashSet<int> { 7 };
            var queue = new Queue<int>([7]);
            IList<int> listed = new[] { 7 };
            var derived = new Derived { 7 };
            IEnumerable<int> tail = new[] { 0, 2 }.Select(x => { Console.Write("s" + x + " "); return 10 / x; });
            foreach (var index in new[] { ^1, ^2, ^0, ^9 })
            {
                Show(() => CHAIN.ElementAt(index));
                Show(() => CHAIN.ElementAtOrDefault(index));
            }

            static void Show(Func<int> call)
            {
                try { Console.WriteLine(call()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }

            class Derived : List<int>;
            """.Replace("CHAIN", chain, StringComparison.Ordinal);

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);

        Assert.Empty(generated.Diagnostics);
        Parity.AssertSame(classic, generated);
        Assert.DoesNotContain(
            generated.GeneratedSources, text => text.Contains("queue = null", StringComparison.Ordinal));
    }

    [Fact]
    public void AnIndexHeldInAVariableReachesTheAnswerFromEitherEndAtGenericAndClosedSites()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var numbers = new[] { 1, 2, 3, 4, 5 };
            var list = new List<int>(numbers);
            for (var distance = 0; distance < 7; distance++)
            {
                foreach (var index in new[] { new Index(distance), new Index(distance, true) })
                {
                    Show(() => numbers.Where(x => x != 2).ElementAt(index));
                    Show(() => list.Select(x => x * 2).ElementAt(index));
                    Show(() => numbers.Select(x => x * 2).Skip(1).ElementAt(index));
                    Show(() => list.Skip(1).Take(3).ElementAtOrDefault(index));
                    Show(() => list.Concat(numbers).ElementAt(index));
                    Show(() => numbers.Append(7).Select(x => x + 1).ElementAt(index));
                    Show(() => list.Where(x => x > 1).Concat(numbers).ElementAtOrDefault(index));
                    Show(() => Generic(numbers, x => x > 1, x => x + 1, index));
                }
            }

            static T Generic<T>(T[] values, Func<T, bool> where, Func<T, T> select, Index index) =>
                values.Where(where).Select(select).ElementAtOrDefault(index)!;

            static void Show<TResult>(Func<TResult> call)
            {
                try { Console.WriteLine(call()); }
                catch (ArgumentOutOfRangeException e) { Console.WriteLine(e.ParamName); }
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }
}
