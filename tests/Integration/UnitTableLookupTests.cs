using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitTableLookupTests
{
    private static OperatorKind NoOperator => Enum.GetValues<OperatorKind>().Max() + 1;

    private static readonly OperatorKind[] Held = [OperatorKind.Where, OperatorKind.Select];

    private static readonly OperatorKind[] Counting = [OperatorKind.Skip, OperatorKind.Take];

    private static TerminalKind NoTerminal => Enum.GetValues<TerminalKind>().Max() + 1;

    public static TheoryData<RootKind> Roots()
    {
        var data = new TheoryData<RootKind>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            data.Add(root);
        }

        return data;
    }

    [Fact]
    public void TheFlatStatesAreEveryKindButTheWindowInOrder()
    {
        Assert.Equal(
            Enum.GetValues<UnitKind>().Where(kind => kind != UnitKind.IListSkipTake),
            UnitTable.States.Select(state => state.Kind));
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void SkipAndTakeLeadFromABareRootToItsWindowAndStayThere(RootKind root)
    {
        var start = UnitTable.Start(root);

        foreach (var op in Counting)
        {
            var window = start.Next(op)!;

            Assert.Equal((UnitKind.IListSkipTake, start), (window.Kind, window.Source));
            Assert.All(Counting, next => Assert.Same(window, window.Next(next)));
            Assert.All(Held, next => Assert.Null(window.Next(next)));
        }
    }

    [Fact]
    public void NoFlatStateButABareRootTakesSkipOrTake()
    {
        foreach (var state in UnitTable.States.Where(state => state.ReferenceClass is not null))
        {
            Assert.All(Counting, op => Assert.Null(state.Next(op)));
        }
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void OnlyAnEdgeThatCanGiveTheEmptyArraySaysSo(RootKind root)
    {
        var start = UnitTable.Start(root);
        var window = start.Next(OperatorKind.Skip)!;

        Assert.Equal(root == RootKind.Array, start.Edge(OperatorKind.Skip)!.Value.MayCollapse);
        Assert.True(start.Edge(OperatorKind.Take)!.Value.MayCollapse);
        Assert.All(Counting, op => Assert.True(window.Edge(op)!.Value.MayCollapse));
    }

    [Fact]
    public void EveryNextStateIsTheStateOfItsKindInTheTable()
    {
        foreach (var state in UnitTable.States)
        {
            foreach (var next in Held.Select(op => state.Next(op)))
            {
                Assert.NotNull(next);
                Assert.Same(UnitTable.States.Single(candidate => candidate.Kind == next.Kind), next);
            }
        }
    }

    [Fact]
    public void AnOperatorOutsideTheEnumHasNoNextStateFromAnyState()
    {
        foreach (var state in UnitTable.States)
        {
            Assert.Null(state.Next(NoOperator));
            Assert.Null(state.Next((OperatorKind)(-1)));
        }
    }

    [Fact]
    public void ATerminalOutsideTheEnumHasNoAnswerInAnyState()
    {
        foreach (var state in UnitTable.States)
        {
            Assert.Null(state.Answer(NoTerminal));
            Assert.Null(state.Answer((TerminalKind)(-1)));
        }
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void AnOperatorOutsideTheEnumIsTheFailingLinkWhereverItStands(RootKind root)
    {
        foreach (var prefix in Prefixes(3))
        {
            foreach (var terminal in Enum.GetValues<TerminalKind>())
            {
                var result = UnitTable.Fold(root, [.. prefix, NoOperator], terminal);

                Assert.False(result.Accepted);
                Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
                Assert.Equal(prefix.Length, result.FailingLink);
            }
        }
    }

    private static IEnumerable<OperatorKind[]> Prefixes(int longest)
    {
        List<OperatorKind[]> level = [[]];
        for (var length = 0; length <= longest; length++)
        {
            foreach (var prefix in level)
            {
                yield return prefix;
            }

            level = [.. level.SelectMany(Extended)];
        }
    }

    private static IEnumerable<OperatorKind[]> Extended(OperatorKind[] prefix) =>
        Held.Select<OperatorKind, OperatorKind[]>(op => [.. prefix, op]);
}
