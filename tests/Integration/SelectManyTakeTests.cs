using Xunit;

namespace LinqLite.Integration.Tests;

// Take behind SelectMany ends the walk at its last element: no inner sequence past it is made and none is moved on,
// whatever the count, and the inner enumerator it stands in is disposed.
public sealed class SelectManyTakeTests
{
    private const string Inners = """
        int[][] groups = { new[] { 1, 2 }, new int[0], new[] { 3 }, new[] { 4, 5, 6 } };

        Func<int[], IEnumerable<int>> lazy = g => Lazy(g);

        static IEnumerable<int> Lazy(int[] items)
        {
            Console.Write("(");
            try
            {
                foreach (var item in items) { Console.Write("y" + item + " "); yield return item; }
            }
            finally { Console.Write(")"); }
        }

        """;

    [Theory]
    [InlineData("-1")]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("3")]
    [InlineData("10")]
    public void EveryTerminalOverATakeBehindSelectManyAnswersAsSystemLinqDoes(string count)
    {
        var chains = LaterOperatorPrograms.Terminals
            .Where(terminal => !terminal.StartsWith(".ElementAt", StringComparison.Ordinal))
            .Select(terminal => "groups.SelectMany(lazy).Take(" + count + ")" + terminal);

        Answers(chains);
    }

    [Theory]
    [InlineData("groups.SelectMany(x => x).Take(3).Where(p).ToList()")]
    [InlineData("groups.SelectMany(x => x).Take(3).Select(f).ToArray()")]
    [InlineData("groups.SelectMany(lazy).Where(p).Take(2).Sum()")]
    [InlineData("groups.SelectMany((g, i) => g).Take(4).ToList()")]
    [InlineData("groups.SelectMany(lazy, (g, x) => x + g.Length).Take(2).ToList()")]
    [InlineData("groups.SelectMany(lazy).Take(3).Take(1).Sum()")]
    [InlineData(
        "groups.SelectMany(lazy).Take(5).Select(x => x == 3 ? throw new InvalidOperationException() : x).Sum()")]
    [InlineData("new[] { 0, 1 }.SelectMany(i => groups[i]).SelectMany(lazy_ => new[] { lazy_ }).Take(1).Count()")]
    public void TheTakeBesideOtherLinksIsSystemLinqs(string chain) => Answers([chain]);

    // What the package readme says stays beside it.
    [Theory]
    [InlineData("groups.SelectMany(lazy).Take(3).ElementAt(1)", "Refused")]
    [InlineData("groups.SelectMany(lazy).Take(3).ElementAtOrDefault(9)", "Refused")]
    [InlineData("groups.Chunk(2).Take(1).Count()", "Refused")]
    [InlineData("groups.SelectMany(lazy).Skip(1).Count()", "Refused")]
    public void WhatStaysBesideTheTakeBehindSelectManyIsReportedRefused(string chain, string outcome)
    {
        var report = Harness.Report(LaterOperatorPrograms.Wrap([chain], Inners)).Report;

        var reported = Assert.Single(
            ReportReader.Chains(report),
            item => item.Chain.Contains("Take", StringComparison.Ordinal)
                || item.Chain.Contains("Skip", StringComparison.Ordinal));
        Assert.Equal(outcome, reported.Outcome);
    }

    private static void Answers(IEnumerable<string> chains) =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Inners), "SelectMany");
}
