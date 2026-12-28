using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleReentrancyTests
{
    private static readonly OracleProgram Program = DefaultOracle.Program;

    private static int Shapes(string family) => int.Parse(
        Program.Modes.Single(line => line.StartsWith("mode: " + family + " ", StringComparison.Ordinal)).Split(' ')[3],
        System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void TheScenarioFamiliesNameTheirModeAndNumber()
    {
        var twice = Shapes("Twice");

        Assert.Equal(0, twice % 2);
        Assert.Contains("mode: Twice all " + twice + " of " + twice + " (fixed set)", Program.Modes);
        Assert.Contains("mode: Nested all " + twice + " of " + twice + " (fixed set)", Program.Modes);
        Assert.Contains("mode: Recursive all " + twice + " of " + twice + " (fixed set)", Program.Modes);
        Assert.True(Shapes("Configuring") <= twice);
    }

    [Fact]
    public void ANestedMethodAndADistinctChainHoldTwoChainSitesEachAndARowedShapeIsOneSiteForAllItsEntries()
    {
        var tableSites = TableStates.Cells * Corpus.EntryCount;
        var rowed = new[]
        {
            "Length3", "Length4", "Length5", "Reach4", "Reach5", "Typed", "Cycle", "Bare", "Distinct", "DeepSkips",
            "WrapperRefusals", "Ranges", "WrapperOrders", "Generated", "Later", "Carried", "Generic", "Proven",
            "Walked", "Short",
        };
        var rowedShapes = rowed.Sum(Shapes);
        var distinctSecondSites = Shapes("Distinct");
        var scenarioSites = Shapes("Twice") + (2 * Shapes("Nested")) + Shapes("Recursive") + Shapes("Configuring");

        Assert.Equal(tableSites + rowedShapes + distinctSecondSites + scenarioSites, Program.Chains);
    }

    [Fact]
    public void ALambdaThatRunsAnotherChainRecordsTheInnerCallsBetweenTheOuterOnes()
    {
        Assert.Equal(
            "Nested.Array.Where.Count.around.Where.Count.n2\t1\t"
            + "NWhere0(0) NWhere0(2) NWhere0(5) Where0(3) NWhere0(-2) NWhere0(2) NWhere0(5) Where0(-2)",
            OracleRecords.Off["Nested.Array.Where.Count.around.Where.Count.n2"]);
    }

    [Fact]
    public void AToListChainInsideASelectorIsOneOfTheNestedShapes()
    {
        var calls = OracleRecords.Off["Nested.Array.Select.Sum.around.Where.Select.ToList.n2"].Split('\t')[2];

        Assert.Contains("NSelect1(", calls, StringComparison.Ordinal);
        Assert.Contains(" Select0(", " " + calls, StringComparison.Ordinal);
        Assert.Contains(Program.Source, chunk => chunk.Contains("List<int> H", StringComparison.Ordinal));
    }

    [Fact]
    public void AChainThatRunsItselfFromItsOwnLambdaRecordsTheCallsOfEveryLevelInBothRounds()
    {
        Assert.Equal(
            "Recursive.Array.Select.Sum.n2\t2|2\t"
            + "Select0(3) Select0(-2) Select0(3) Select0(3) Select0(-2) Select0(-2) Select0(3) Select0(3) Select0(-2) "
            + "Select0(3) Select0(3) Select0(-2) Select0(-2) Select0(-2) "
            + "Select0(-2) Select0(3) Select0(-2) Select0(-2) Select0(3) Select0(3) Select0(-2) Select0(-2) Select0(3) "
            + "Select0(-2) Select0(-2) Select0(3) Select0(3) Select0(3)",
            OracleRecords.Off["Recursive.Array.Select.Sum.n2"]);
    }

    [Fact]
    public void AChainThatRunsItselfWhileItsLastArgumentIsBeingBuiltRecordsTheCallsOfEveryLevelInBothRounds()
    {
        Assert.Equal(
            "Configuring.Array.Where.Where.Count.n2\t1|1\t"
            + "Where0(3) Where1(3) Where0(-2) Where0(3) Where1(3) Where0(-2) Where0(3) Where1(3) Where0(-2) "
            + "Where0(-2) Where0(3) Where1(3) Where0(-2) Where0(3) Where1(3) Where0(-2) Where0(3) Where1(3)",
            OracleRecords.Off["Configuring.Array.Where.Where.Count.n2"]);
    }

    [Fact]
    public void TheSameSiteRunTwiceRecordsBothOutcomesAndTheSecondRunSucceedsAfterTheFirstThrew()
    {
        Assert.Equal(
            "Twice.Array.Where.Count.throwPredicate\t!System.InvalidOperationException|3\t"
            + "Where0(3) Where0(-2) Where0(7) Where0(5) Where0(0) Where0(7) Where0(-2) Where0(3)",
            OracleRecords.Off["Twice.Array.Where.Count.throwPredicate"]);
        Assert.Equal(
            "Twice.Array.Where.Count.nullPredicate\t"
            + "!System.ArgumentNullException(predicate)|!System.ArgumentNullException(predicate)\t",
            OracleRecords.Off["Twice.Array.Where.Count.nullPredicate"]);
    }

    [Fact]
    public void TheFirstListIsShownAgainAfterTheSecondRoundOverAReversedSourceAndKeepsItsOwnContents()
    {
        Assert.Equal(
            "Twice.Array.Where.Select.ToList.n5\t[6,14,10]|[10,14,6]|[6,14,10]\t"
            + "Where0(3) Select1(3) Where0(-2) Where0(7) Select1(7) Where0(0) Where0(5) Select1(5) "
            + "Where0(5) Select1(5) Where0(0) Where0(7) Select1(7) Where0(-2) Where0(3) Select1(3)",
            OracleRecords.Off["Twice.Array.Where.Select.ToList.n5"]);
        var records = OracleRecords.Off.Where(pair => pair.Key.StartsWith("Recursive.", StringComparison.Ordinal)
            && pair.Key.Contains("ToList", StringComparison.Ordinal)
            && pair.Key.EndsWith(".n5", StringComparison.Ordinal));
        Assert.All(records, pair => Assert.Equal(3, pair.Value.Split('\t')[1].Split('|').Length));
        Assert.All(records, pair => Assert.Equal(pair.Value.Split('\t')[1].Split('|')[0],
            pair.Value.Split('\t')[1].Split('|')[2]));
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
