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
