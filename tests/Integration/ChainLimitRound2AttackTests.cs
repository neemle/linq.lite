// Provenance: LINQ-377, FULL, round 2.
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainLimitRound2AttackTests
{
    private const string Usings =
        "using System;\nusing System.Linq;\n";

    [Fact]
    public void DistinctAfterAnonymousProjectionDoesNotWarn()
    {
        Check(
            ".Distinct().Count()",
            "Distinct");
    }

    [Fact]
    public void PairDictionaryAfterAnonymousProjectionDoesNotWarn()
    {
        Check(
            ".Select(y => (y.x, y.x + 1)).ToDictionary().Count",
            "ToDictionary");
    }

    private static void Check(string tail, string refusedLink)
    {
        var token = TestContext.Current.CancellationToken;

        string Program(int filters) =>
            Usings
            + "Console.WriteLine(new[] { 1, 2 }"
            + ".Select(x => new { x })"
            + string.Concat(Enumerable.Repeat(
                ".Where(y => y.x > 0)", filters))
            + tail
            + ");\n";

        token.ThrowIfCancellationRequested();

        var within = Harness.Report(
            Program(ChainLimit.CallsBeforeTheLast - 2));

        var control = Assert.Single(
            ReportReader.Chains(within.Report));

        Assert.Equal("LinkOutsideUnitTable", control.Reason);
        Assert.Equal(refusedLink, control.Link);

        token.ThrowIfCancellationRequested();

        var over = Harness.Report(
            Program(ChainLimit.CallsBeforeTheLast - 1));

        token.ThrowIfCancellationRequested();

        Assert.DoesNotContain(over.Report,
            d => d.Id == ReportDescriptors.ChainTooLongId);

        var actual = Assert.Single(
            ReportReader.Chains(over.Report));

        Assert.Equal(control.Reason, actual.Reason);
        Assert.Equal(control.Link, actual.Link);
    }
}
