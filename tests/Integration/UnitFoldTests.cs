using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitFoldTests
{
    public static TheoryData<RootKind, OperatorKind[], UnitKind> AcceptedChains => new()
    {
        { RootKind.Array, [OperatorKind.Where], UnitKind.ArrayWhere },
        { RootKind.Array, [OperatorKind.Select], UnitKind.ArraySelect },
        { RootKind.Array, [OperatorKind.Where, OperatorKind.Select], UnitKind.ArrayWhereSelect },
        { RootKind.Array, [OperatorKind.Where, OperatorKind.Where], UnitKind.ArrayWhere },
        { RootKind.Array, [OperatorKind.Select, OperatorKind.Select], UnitKind.ArraySelect },
        { RootKind.Array, [OperatorKind.Where, OperatorKind.Select, OperatorKind.Select], UnitKind.ArrayWhereSelect },
        { RootKind.List, [OperatorKind.Where], UnitKind.ListWhere },
        { RootKind.List, [OperatorKind.Select], UnitKind.ListSelect },
        { RootKind.List, [OperatorKind.Where, OperatorKind.Select], UnitKind.ListWhereSelect },
        { RootKind.List, [OperatorKind.Where, OperatorKind.Where], UnitKind.ListWhere },
        { RootKind.List, [OperatorKind.Select, OperatorKind.Select], UnitKind.ListSelect },
        { RootKind.List, [OperatorKind.Where, OperatorKind.Select, OperatorKind.Select], UnitKind.ListWhereSelect },
    };

    public static TheoryData<RootKind, OperatorKind[], int> RefusedChains => new()
    {
        { RootKind.Array, [OperatorKind.Select, OperatorKind.Where], 1 },
        { RootKind.Array, [OperatorKind.Where, OperatorKind.Select, OperatorKind.Where], 2 },
        { RootKind.Array, [OperatorKind.Select, OperatorKind.Select, OperatorKind.Where], 2 },
        { RootKind.Array, [OperatorKind.Select, OperatorKind.Where, OperatorKind.Select], 1 },
        { RootKind.List, [OperatorKind.Select, OperatorKind.Where], 1 },
        { RootKind.List, [OperatorKind.Where, OperatorKind.Select, OperatorKind.Where], 2 },
        { RootKind.List, [OperatorKind.Select, OperatorKind.Select, OperatorKind.Where], 2 },
        { RootKind.List, [OperatorKind.Select, OperatorKind.Where, OperatorKind.Select], 1 },
    };

    [Theory]
    [MemberData(nameof(AcceptedChains))]
    public void FoldGivesTheStateTheReferenceGives(RootKind root, OperatorKind[] operators, UnitKind expected)
    {
        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            var result = UnitTable.Fold(root, operators, terminal);

            Assert.True(result.Accepted);
            Assert.Equal(expected, result.State?.Kind);
            Assert.Null(result.Refusal);
        }
    }

    [Theory]
    [MemberData(nameof(RefusedChains))]
    public void FoldRefusesAMissingNextAtTheIndexOfTheFailingLink(RootKind root, OperatorKind[] operators, int failingLink)
    {
        var result = UnitTable.Fold(root, operators, TerminalKind.Count);

        Assert.False(result.Accepted);
        Assert.Null(result.State);
        Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
        Assert.Equal(failingLink, result.FailingLink);
    }

    [Theory]
    [InlineData(RootKind.Array, TerminalKind.Count)]
    [InlineData(RootKind.Array, TerminalKind.Sum)]
    [InlineData(RootKind.Array, TerminalKind.ToList)]
    [InlineData(RootKind.List, TerminalKind.Count)]
    [InlineData(RootKind.List, TerminalKind.Sum)]
    [InlineData(RootKind.List, TerminalKind.ToList)]
    public void TerminalOnTheBareRootIsTheFailingLink(RootKind root, TerminalKind terminal)
    {
        var result = UnitTable.Fold(root, [], terminal);

        Assert.False(result.Accepted);
        Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
        Assert.Equal(0, result.FailingLink);
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void TerminalWithoutAnAnswerIsTheFailingLinkAfterTheOperators(RootKind root)
    {
        var result = UnitTable.Fold(root, [], (TerminalKind)99);

        Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
        Assert.Equal(0, result.FailingLink);

        var afterTwo = UnitTable.Fold(root, [OperatorKind.Where, OperatorKind.Select], (TerminalKind)99);

        Assert.Equal(RefusalReason.LinkOutsideUnitTable, afterTwo.Refusal);
        Assert.Equal(2, afterTwo.FailingLink);
    }

    [Fact]
    public void ARootKindOutsideTheTableHasNoStartState()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UnitTable.Start((RootKind)99));
    }

    [Theory]
    [InlineData(RootKind.Array, UnitKind.ArrayRoot)]
    [InlineData(RootKind.List, UnitKind.ListRoot)]
    public void EachRootStartsInItsOwnRootState(RootKind root, UnitKind expected)
    {
        Assert.Equal(expected, UnitTable.Start(root).Kind);
    }

    [Fact]
    public void NoStateOfOneRootLeadsIntoTheOther()
    {
        foreach (var state in UnitTable.States)
        {
            var family = state.Name[..4];
            foreach (var op in Enum.GetValues<OperatorKind>())
            {
                if (state.Next(op) is { } next)
                {
                    Assert.Equal(family, next.Name[..4]);
                }
            }
        }
    }

    [Fact]
    public void EachTerminalHasItsOwnEmission()
    {
        foreach (var state in new[] { UnitTable.ArrayWhere, UnitTable.ListWhere })
        {
            var emissions = Enum.GetValues<TerminalKind>().Select(t => state.Answer(t)).ToList();

            Assert.Equal(
                [TerminalEmission.FusedCount, TerminalEmission.FusedSum, TerminalEmission.FusedToList],
                emissions.Select(e => e!.Value));
            Assert.Equal(emissions.Count, emissions.Distinct().Count());
        }
    }

    [Fact]
    public void ReferenceClassOfEachStateIsNamed()
    {
        Assert.Null(UnitTable.ArrayRoot.ReferenceClass);
        Assert.Equal("ArrayWhereIterator", UnitTable.ArrayWhere.ReferenceClass);
        Assert.Equal("ArraySelectIterator", UnitTable.ArraySelect.ReferenceClass);
        Assert.Equal("ArrayWhereSelectIterator", UnitTable.ArrayWhereSelect.ReferenceClass);
        Assert.Null(UnitTable.ListRoot.ReferenceClass);
        Assert.Equal("ListWhereIterator", UnitTable.ListWhere.ReferenceClass);
        Assert.Equal("ListSelectIterator", UnitTable.ListSelect.ReferenceClass);
        Assert.Equal("ListWhereSelectIterator", UnitTable.ListWhereSelect.ReferenceClass);
    }
}
