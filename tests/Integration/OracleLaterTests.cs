using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

// The later operators' own family of the oracle, built and run as one program: small enough to run alone.
[Collection(nameof(WholeCorpusCollection))]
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
        AssertNulled(records, "nullSource", link => true, SourceName);
        AssertNulled(records, "nullPredicate", link => link == "Where", link => "predicate");
        AssertNulled(records, "nullSelector", link => link == "Select", link => "selector");
    }

    private static readonly string[] Outer = ["Join", "LeftJoin", "RightJoin", "GroupJoin"];
    private static readonly string[] First =
        ["Union", "UnionBy", "Except", "ExceptBy", "Intersect", "IntersectBy", "Zip", "ZipSelector"];

    private static string SourceName(string link) =>
        Outer.Contains(link) ? "outer" : First.Contains(link) ? "first" : "source";

    // The rule the outcome tests hold every family to: the argument of its link fails, before any lambda runs.
    private static void AssertNulled(
        string[] records, string entry, Func<string, bool> holds, Func<string, string> argument)
    {
        var rows = records.Select(record => record.Split('\t'))
            .Select(fields => (Id: fields[0].Split('.'), Fields: fields))
            .Where(row => row.Id[^1] == entry && holds(row.Id[3]))
            .ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.Equal(
            "!System.ArgumentNullException(" + argument(row.Id[3]) + ")", row.Fields[1]));
        Assert.All(rows, row => Assert.Empty(row.Fields[2]));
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
