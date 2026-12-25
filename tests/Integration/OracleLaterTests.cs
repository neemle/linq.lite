using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

// The later operators' own family of the oracle, built and run as one program: small enough to run alone.
public sealed class OracleLaterTests
{
    private static readonly IReadOnlyList<ChainSpec> Chains =
        [.. OracleSet.Default.Chains().Where(chain => chain.Family == ChainFamily.Later)];

    [Fact]
    public void EveryShapeOfTheLaterFamilyIsInterceptedAndGivesTheRecordsOfSystemLinq()
    {
        var program = ProgramWriter.Write(Chains);

        var classic = Harness.Classic(program);
        var run = Harness.Report(program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Result.Diagnostics);
        Assert.Null(run.Result.Failure);
        var reported = ReportReader.Chains(run.Report);
        Assert.Equal(Chains.Select(chain => chain.Shape.Key).Distinct().Count(), reported.Length);
        Assert.All(reported, chain => Assert.True(chain.Outcome == "Intercepted", chain.ToString()));
        Assert.All(Chains, chain => Assert.True(chain.Shape.Accepted, chain.Id));
        var expected = classic.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var records = run.Result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(Chains.Count, expected.Length);
        Assert.Equal(expected, records);
        AssertNulled(records, "nullSource", "source");
        AssertNulled(records, "nullPredicate", "predicate");
        AssertNulled(records, "nullSelector", "selector");
    }

    // The rule the outcome tests hold every family to: the argument of its link fails, before any lambda runs.
    private static void AssertNulled(string[] records, string entry, string argument)
    {
        var rows = records.Select(record => record.Split('\t'))
            .Where(fields => fields[0].EndsWith("." + entry, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows, fields => Assert.Equal("!System.ArgumentNullException(" + argument + ")", fields[1]));
        Assert.All(rows, fields => Assert.Empty(fields[2]));
    }

    [Fact]
    public void NoOperationOfTheLaterFamilyTakesTheOverflowSettingOfTheConsumer()
    {
        var run = Harness.Generate([ProgramWriter.Write(Chains)]);

        Assert.Empty(run.DriverDiagnostics);
        Assert.NotEmpty(run.Sources);
        Assert.Empty(run.Sources.SelectMany(OverflowContexts.Inherited).Distinct());
    }
}
