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

    [Fact]
    public void ReducingTerminalOverACollectionAnswersAsSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Collections.ObjectModel;
            using System.Linq;

            var set = new HashSet<int> { 3, 1, 2 };
            var queue = new Queue<double>(new[] { 2.0, double.NaN, -0.0 });
            var listed = new Collection<long> { 5, 4 };
            var text = "bac";
            Console.WriteLine(set.Average());
            Console.WriteLine(set.LongCount());
            Console.WriteLine(set.MinBy(x => -x));
            Console.WriteLine(set.Max(x => (long)x));
            Console.WriteLine(queue.Sum());
            Console.WriteLine(queue.Min());
            Console.WriteLine(queue.Max());
            Console.WriteLine(listed.Sum());
            Console.WriteLine(listed.Where(x => x > 4).Average());
            Console.WriteLine(text.Max());
            Console.WriteLine(text.Contains('a', null));
            Console.WriteLine(new HashSet<string>().Min());
            """;

        Parity.Intercepted(source);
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
