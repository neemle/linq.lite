using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DefaultValueTerminalTests
{
    private static readonly string[] Terminals =
    [
        "FirstOrDefault(T.D())",
        "FirstOrDefault(x => T.P(x), T.D())",
        "LastOrDefault(T.D())",
        "LastOrDefault(x => T.P(x), T.D())",
        "SingleOrDefault(T.D())",
        "SingleOrDefault(x => T.P(x), T.D())",
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryDefaultValueOverloadAnswersAndCallsItsLambdasAsSystemLinq(bool overList)
    {
        var sites = (from chain in TracedSites.Chains
                     from terminal in Terminals
                     select chain + "." + terminal).ToArray();

        var result = Parity.Intercepted(TracedSites.Source(overList, sites));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => Parity.Links("a" + site)), Parity.InterceptorCount(result));
    }

    [Fact]
    public void ADefaultValueOfAGenericElementComesBackFromEveryStateOfAGenericSite()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var numbers = new[] { 1, 2, 3 };
            var words = new[] { "a", "bb" };
            Run(numbers, x => x > 1, x => x + 1, -1);
            Run(numbers, x => x > 9, x => x + 1, -1);
            Run(new int[0], x => x > 9, x => x, 5);
            Run(words, x => x.Length > 5, x => x + "!", "none");
            Run(words, x => x.Length > 0, x => x + "!", null!);

            static void Run<T>(T[] source, Func<T, bool> where, Func<T, T> select, T fallback)
            {
                var list = new List<T>(source);
                Console.WriteLine(source.Where(where).FirstOrDefault(fallback));
                Console.WriteLine(source.Where(where).LastOrDefault(fallback));
                Console.WriteLine(list.Where(where).FirstOrDefault(fallback));
                Console.WriteLine(source.Select(select).FirstOrDefault(fallback));
                Console.WriteLine(list.Select(select).LastOrDefault(fallback));
                Console.WriteLine(source.Where(where).Select(select).LastOrDefault(where, fallback));
                Console.WriteLine(list.Where(where).Select(select).FirstOrDefault(where, fallback));
                try { Console.WriteLine(source.Select(select).SingleOrDefault(fallback)); }
                catch (InvalidOperationException e) { Console.WriteLine(e.Message); }
                try { Console.WriteLine(list.Where(where).SingleOrDefault(where, fallback)); }
                catch (InvalidOperationException e) { Console.WriteLine(e.Message); }
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void ANullPredicateIsRejectedUnderItsNameBeforeTheDefaultIsAnswered()
    {
        const string source = """
            using System;
            using System.Linq;

            Func<int, bool> none = null!;
            foreach (var values in new[] { new int[0], new[] { 1 } })
            {
                try { Console.WriteLine(values.Where(x => true).FirstOrDefault(none, 1)); }
                catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
                try { Console.WriteLine(values.Select(x => x).LastOrDefault(none, 1)); }
                catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
                try { Console.WriteLine(values.Skip(1).SingleOrDefault(none, 1)); }
                catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }
}
