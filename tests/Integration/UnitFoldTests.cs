using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitFoldTests
{
    public static TheoryData<OperatorKind[], UnitKind> AcceptedChains => new()
    {
        { [OperatorKind.Where], UnitKind.ArrayWhere },
        { [OperatorKind.Select], UnitKind.ArraySelect },
        { [OperatorKind.Where, OperatorKind.Select], UnitKind.ArrayWhereSelect },
        { [OperatorKind.Where, OperatorKind.Where], UnitKind.ArrayWhere },
        { [OperatorKind.Select, OperatorKind.Select], UnitKind.ArraySelect },
        { [OperatorKind.Where, OperatorKind.Select, OperatorKind.Select], UnitKind.ArrayWhereSelect },
    };

    public static TheoryData<OperatorKind[], int> RefusedChains => new()
    {
        { [OperatorKind.Select, OperatorKind.Where], 1 },
        { [OperatorKind.Where, OperatorKind.Select, OperatorKind.Where], 2 },
        { [OperatorKind.Select, OperatorKind.Select, OperatorKind.Where], 2 },
        { [OperatorKind.Select, OperatorKind.Where, OperatorKind.Select], 1 },
    };

    [Theory]
    [MemberData(nameof(AcceptedChains))]
    public void FoldOverArrayRootGivesTheStateTheReferenceGives(OperatorKind[] operators, UnitKind expected)
    {
        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            var result = UnitTable.Fold(RootKind.Array, operators, terminal);

            Assert.True(result.Accepted);
            Assert.Equal(expected, result.State?.Kind);
            Assert.Null(result.Refusal);
        }
    }

    [Theory]
    [MemberData(nameof(RefusedChains))]
    public void FoldRefusesAMissingNextAtTheIndexOfTheFailingLink(OperatorKind[] operators, int failingLink)
    {
        var result = UnitTable.Fold(RootKind.Array, operators, TerminalKind.Count);

        Assert.False(result.Accepted);
        Assert.Null(result.State);
        Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
        Assert.Equal(failingLink, result.FailingLink);
    }

    [Theory]
    [InlineData(TerminalKind.Count)]
    [InlineData(TerminalKind.Sum)]
    [InlineData(TerminalKind.ToList)]
    public void TerminalOnTheBareArrayRootIsTheFailingLink(TerminalKind terminal)
    {
        var result = UnitTable.Fold(RootKind.Array, [], terminal);

        Assert.False(result.Accepted);
        Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
        Assert.Equal(0, result.FailingLink);
    }

    [Fact]
    public void TerminalWithoutAnAnswerIsTheFailingLinkAfterTheOperators()
    {
        var result = UnitTable.Fold(RootKind.Array, [], (TerminalKind)99);

        Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
        Assert.Equal(0, result.FailingLink);

        var afterTwo = UnitTable.Fold(RootKind.Array, [OperatorKind.Where, OperatorKind.Select], (TerminalKind)99);

        Assert.Equal(RefusalReason.LinkOutsideUnitTable, afterTwo.Refusal);
        Assert.Equal(2, afterTwo.FailingLink);
    }

    [Fact]
    public void EachTerminalHasItsOwnEmission()
    {
        var emissions = Enum.GetValues<TerminalKind>().Select(t => UnitTable.ArrayWhere.Answer(t)).ToList();

        Assert.Equal(
            [TerminalEmission.FusedCount, TerminalEmission.FusedSum, TerminalEmission.FusedToList],
            emissions.Select(e => e!.Value));
        Assert.Equal(emissions.Count, emissions.Distinct().Count());
    }

    [Fact]
    public void ReferenceClassOfEachStateIsNamed()
    {
        Assert.Null(UnitTable.ArrayRoot.ReferenceClass);
        Assert.Equal("ArrayWhereIterator", UnitTable.ArrayWhere.ReferenceClass);
        Assert.Equal("ArraySelectIterator", UnitTable.ArraySelect.ReferenceClass);
        Assert.Equal("ArrayWhereSelectIterator", UnitTable.ArrayWhereSelect.ReferenceClass);
    }
}
