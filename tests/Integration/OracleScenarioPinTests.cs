using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleScenarioPinTests
{
    private const int TableCells = 84;
    private const int CorpusEntries = 16;
    private const int TableSites = TableCells * CorpusEntries;
    private const int RowedShapes = 78 + 188 + 384 + 12 + 256 + 268 + 28 + 8;
    private const int DistinctSecondSites = 28;
    private const int ScenarioSites = 18 + (2 * 18) + 18 + 14;

    private static readonly OracleProgram Program = OracleProgram.Build();

    public static TheoryData<string, string> NestedInner => new()
    {
        { "CountPredicate", "Where.Count" },
        { "AnyPredicate", "Select.Sum" },
        { "AllPredicate", "Where.Count" },
    };

    [Fact]
    public void TheScenarioFamiliesHoldEighteenEighteenEighteenAndFourteenShapesByLiteral()
    {
        Assert.Contains("mode: Twice all 18 of 18 (fixed set)", Program.Modes);
        Assert.Contains("mode: Nested all 18 of 18 (fixed set)", Program.Modes);
        Assert.Contains("mode: Recursive all 18 of 18 (fixed set)", Program.Modes);
        Assert.Contains("mode: Configuring all 14 of 14 (fixed set)", Program.Modes);
    }

    [Fact]
    public void TheChainSitesOfTheProgramAreTheSumOfTheLiteralFamilySizes()
    {
        var cells = UnitTable.States.Sum(state =>
            Enum.GetValues<OperatorKind>().Count(op => state.Next(op) is not null)
            + Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null));

        Assert.Equal(TableCells, cells);
        Assert.Equal(CorpusEntries, Corpus.EntryCount);
        Assert.Equal(2680, TableSites + RowedShapes + DistinctSecondSites + ScenarioSites);
        Assert.Equal(TableSites + RowedShapes + DistinctSecondSites + ScenarioSites, Program.Chains);
    }

    [Theory]
    [InlineData("Twice")]
    [InlineData("Recursive")]
    [InlineData("Configuring")]
    public void EveryPlainScenarioFamilyHoldsAChainOfEachPredicateTerminalOverBothRoots(string family)
    {
        foreach (var root in new[] { "Array", "List" })
        {
            foreach (var terminal in new[] { "CountPredicate", "AnyPredicate", "AllPredicate" })
            {
                Assert.Contains(family + "." + root + ".Where.Select." + terminal + ".n2", OracleRecords.Off.Keys);
            }
        }
    }

    [Theory]
    [MemberData(nameof(NestedInner))]
    public void TheNestedFamilyHoldsAChainOfEachPredicateTerminalAroundItsInnerChainOverBothRoots(
        string terminal,
        string inner)
    {
        foreach (var root in new[] { "Array", "List" })
        {
            var key = "Nested." + root + ".Where.Select." + terminal + ".around." + inner + ".n2";
            Assert.Contains(key, OracleRecords.Off.Keys);
        }
    }
}
