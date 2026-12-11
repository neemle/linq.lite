using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleReentrancyTests
{
    private static readonly OracleProgram Program = OracleProgram.Build();

    private static string Levels(string calls) => calls + " " + calls;

    [Fact]
    public void TheScenarioFamiliesNameTheirModeAndNumber()
    {
        Assert.Contains("mode: Twice all 12 of 12 (cap 500, seed " + Sampling.Seed + ")", Program.Modes);
        Assert.Contains("mode: Nested all 12 of 12 (cap 500, seed " + Sampling.Seed + ")", Program.Modes);
        Assert.Contains("mode: Recursive all 12 of 12 (cap 500, seed " + Sampling.Seed + ")", Program.Modes);
        Assert.Contains("mode: Configuring all 8 of 8 (cap 500, seed " + Sampling.Seed + ")", Program.Modes);
    }

    [Fact]
    public void ANestedMethodHoldsTwoChainSitesSoTheReportCountsMoreChainsThanTheProgramHasRecords()
    {
        Assert.Equal(12 * Corpus.EntryCount, Program.Chains - Program.Records);
    }

    [Fact]
    public void ALambdaThatRunsAnotherChainRecordsTheInnerCallsBetweenTheOuterOnes()
    {
        Assert.Equal(
            "Nested.Array.Where.Count.around.Where.Count.n2\t1\tNWhere0(0) NWhere0(2) NWhere0(5) Where0(3) NWhere0(-2) NWhere0(2) NWhere0(5) Where0(-2)",
            OracleRecords.Off["Nested.Array.Where.Count.around.Where.Count.n2"]);
    }

    [Fact]
    public void AToListChainInsideASelectorIsOneOfTheNestedShapes()
    {
        var calls = OracleRecords.Off["Nested.Array.Select.Sum.around.Where.Select.ToList.n2"].Split('\t')[2];

        Assert.Contains("NSelect1(", calls, StringComparison.Ordinal);
        Assert.Contains(" Select0(", " " + calls, StringComparison.Ordinal);
        Assert.Contains("List<int> H", Program.Source, StringComparison.Ordinal);
    }

    [Fact]
    public void AChainThatRunsItselfFromItsOwnLambdaRecordsTheCallsOfEveryLevel()
    {
        Assert.Equal(
            "Recursive.Array.Select.Sum.n2\t2|2\t" + Levels("Select0(3) Select0(-2) Select0(3) Select0(3) Select0(-2) Select0(-2) Select0(3) Select0(3) Select0(-2) Select0(3) Select0(3) Select0(-2) Select0(-2) Select0(-2)"),
            OracleRecords.Off["Recursive.Array.Select.Sum.n2"]);
    }

    [Fact]
    public void AChainThatRunsItselfWhileItsLastArgumentIsBeingBuiltRecordsTheCallsOfEveryLevel()
    {
        Assert.Equal(
            "Configuring.Array.Where.Where.Count.n2\t1|1\t" + Levels("Where0(3) Where1(3) Where0(-2) Where0(3) Where1(3) Where0(-2) Where0(3) Where1(3) Where0(-2)"),
            OracleRecords.Off["Configuring.Array.Where.Where.Count.n2"]);
    }

    [Fact]
    public void TheSameSiteRunTwiceRecordsBothOutcomesAndTheSecondRunSucceedsAfterTheFirstThrew()
    {
        Assert.Equal(
            "Twice.Array.Where.Count.throwPredicate\t!System.InvalidOperationException|3\tWhere0(3) Where0(-2) Where0(7) Where0(3) Where0(-2) Where0(7) Where0(0) Where0(5)",
            OracleRecords.Off["Twice.Array.Where.Count.throwPredicate"]);
        Assert.Equal(
            "Twice.Array.Where.Count.nullPredicate\t!System.ArgumentNullException(predicate)|!System.ArgumentNullException(predicate)\t",
            OracleRecords.Off["Twice.Array.Where.Count.nullPredicate"]);
    }

    [Fact]
    public void ADroppedCorpusEntryUncoversTheScenarioShapesOverThatSource()
    {
        var uncovered = Coverage.Uncovered(["n1"]);

        Assert.Contains("Recursive chain Select.Sum of the Array root over One", uncovered);
        Assert.Contains("Nested chain Where.Count around Where.Count of the List root over One", uncovered);
        Assert.Contains("Configuring chain Where.Where.Count of the Array root over One", uncovered);
        Assert.Contains("Twice chain Where.Select.ToList of the List root over One", uncovered);
    }
}
