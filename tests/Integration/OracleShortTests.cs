using LinqLite.Generator;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

// The oracle's family of short chains, built and run as one program: small enough to run alone.
[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleShortTests
{
    private static readonly IReadOnlyList<ChainSpec> Chains =
        [.. OracleSet.Default.Chains().Where(chain => chain.Family == ChainFamily.Short)];

    [Fact]
    public void EveryShortChainIsInterceptedAndGivesTheRecordsOfSystemLinq()
    {
        var program = ProgramWriter.Write(Chains);

        var classic = Harness.Classic(program);
        var run = Harness.Report(program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Result.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(run.Result.Failure);
        var reported = ReportReader.Chains(run.Report);
        Assert.All(reported, chain => Assert.True(
            chain.Id == ReportDescriptors.InterceptedId, chain.Chain + " " + chain.Reason));
        Assert.Equal(
            Chains.Select(chain => chain.Shape).DistinctBy(shape => shape.Key).Select(shape => shape.ReportText)
                .Order(StringComparer.Ordinal),
            reported.Select(chain => chain.Chain).Order(StringComparer.Ordinal));
        var expected = Lines(classic);
        Assert.Equal(Chains.Count, expected.Length);
        Assert.Equal(expected, Lines(run.Result));
    }

    private static string[] Lines(HarnessResult result) =>
        result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
}
