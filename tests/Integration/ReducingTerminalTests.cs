using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReducingTerminalTests
{
    [Theory]
    [MemberData(nameof(ReducingTerminalPrograms.Names), MemberType = typeof(ReducingTerminalPrograms))]
    public void ReducingTerminalBehindAChainAnswersAndCallsAsSystemLinq(string family)
    {
        var source = ReducingTerminalPrograms.Source(family);

        Parity.Intercepted(source);

        var chains = ReportReader.Chains(Harness.Report(source).Report);
        Assert.All(chains, chain => Assert.Equal(ReportDescriptors.InterceptedId, chain.Id));
    }

    // Behind a Select to an anonymous type the site is generic: the terminal reaches the carrier by its interface.
    [Fact]
    public void ReducingTerminalAtAGenericSiteAnswersAsSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var v = new[] { 3, 1, 2 };
            var names = v.Select(x => new { Name = "n" + x, Size = x });
            Console.WriteLine(v.Select(x => new { x }).LongCount());
            Console.WriteLine(v.Select(x => new { x }).Sum(y => (long)y.x));
            Console.WriteLine(v.Select(x => new { x }).Average(y => y.x));
            Console.WriteLine(v.Select(x => new { x }).Max(y => y.x));
            Console.WriteLine(v.Select(x => new { x }).Select(y => (long)y.x).Sum());
            Console.WriteLine(v.Select(x => new { x }).Min(y => y.x.ToString()));
            Console.WriteLine(v.Select(x => new { x }).MinBy(y => y.x));
            Console.WriteLine(v.Select(x => new { x }).MaxBy(y => y.x, Comparer<int>.Default));
            Console.WriteLine(v.Where(x => x > 1).Select(x => new { x }).Contains(new { x = 2 }, null));
            """;

        Parity.Intercepted(source);
    }
}
