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

    private static readonly UnitKind[] Structural =
    [
        UnitKind.IListSkipTake, UnitKind.IListSkipTakeSelect, UnitKind.IEnumerableWhere,
        UnitKind.IEnumerableWhereSelect, UnitKind.AppendPrepend1,
    ];

    [Fact]
    public void TheFlatStatesAreEveryKindButTheStructuralOnesInOrder()
    {
        Assert.Equal(
            Enum.GetValues<UnitKind>().Except(Structural),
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
        }
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void ASelectAroundACountLeadsToOneSelectWindowOverTheRootAndStaysThere(RootKind root)
    {
        var start = UnitTable.Start(root);
        var select = start.Next(OperatorKind.Select)!;
        var window = select.Next(OperatorKind.Skip)!;

        Assert.Equal((UnitKind.IListSkipTakeSelect, start), (window.Kind, window.Source));
        Assert.Same(window, select.Next(OperatorKind.Take));
        Assert.Same(window, start.Next(OperatorKind.Take)!.Next(OperatorKind.Select));
        Assert.All(Counting.Append(OperatorKind.Select), next => Assert.Same(window, window.Next(next)));
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void WhereAfterAWindowNestsAsTheReferenceNestsAndTakesNoCount(RootKind root)
    {
        var start = UnitTable.Start(root);
        var windows = new[]
        {
            start.Next(OperatorKind.Skip)!, start.Next(OperatorKind.Select)!.Next(OperatorKind.Take)!,
        };

        foreach (var window in windows)
        {
            var where = window.Next(OperatorKind.Where)!;
            var selected = where.Next(OperatorKind.Select)!;
            var again = selected.Next(OperatorKind.Where)!;

            Assert.Equal((UnitKind.IEnumerableWhere, window), (where.Kind, where.Source));
            Assert.Same(where, where.Next(OperatorKind.Where));
            Assert.Equal((UnitKind.IEnumerableWhereSelect, window), (selected.Kind, selected.Source));
            Assert.Same(selected, selected.Next(OperatorKind.Select));
            Assert.Equal((UnitKind.IEnumerableWhere, selected), (again.Kind, again.Source));
            Assert.All([where, selected, again], state =>
            {
                Assert.All(Counting, op => Assert.Null(state.Next(op)));
                Assert.All(Held, op => Assert.False(state.MayCollapse(op)));
            });
        }
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void AStateOfWhereOverAWindowEnumeratesAsTheFlatEnumerableWhereDoes(RootKind root)
    {
        var where = UnitTable.Start(root).Next(OperatorKind.Skip)!.Next(OperatorKind.Where)!;
        var states = new[] { where, where.Next(OperatorKind.Select)! };
        var walk = root == RootKind.Array ? WalkForm.Array : WalkForm.LiveIndex;

        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            Assert.All(states, state => Assert.Equal(
                (UnitTable.ArrayIEnumerableWhere.Answer(terminal), walk),
                (state.Answer(terminal), state.Walk(terminal))));
        }
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void ACountAfterAWhereOverAWindowIsRefusedAtThatLink(RootKind root)
    {
        OperatorKind[] held = [OperatorKind.Skip, OperatorKind.Where, OperatorKind.Select];

        foreach (var op in Counting)
        {
            var result = UnitTable.Fold(root, [.. held, op], TerminalKind.Count);

            Assert.Equal((RefusalReason.LinkOutsideUnitTable, held.Length), (result.Refusal, result.FailingLink));
        }
    }

    [Fact]
    public void NoFlatStateButABareRootOrASelectTakesSkipOrTake()
    {
        var others = UnitTable.States.Where(state => state.ReferenceClass is not null)
            .Except([UnitTable.ArraySelect, UnitTable.ListSelect]);

        foreach (var state in others)
        {
            Assert.All(Counting, op => Assert.Null(state.Next(op)));
        }
    }

    [Theory]
    [InlineData(RootKind.Array, OperatorKind.Skip, true, true)]
    [InlineData(RootKind.Array, OperatorKind.Take, true, true)]
    [InlineData(RootKind.List, OperatorKind.Skip, false, true)]
    [InlineData(RootKind.List, OperatorKind.Take, true, false)]
    public void ACountOverASelectSaysWhetherItCanGiveTheEmptyArrayOrTheSelect(
        RootKind root,
        OperatorKind op,
        bool collapses,
        bool keeps)
    {
        var select = UnitTable.Start(root).Next(OperatorKind.Select)!;

        var edge = select.Edge(op)!.Value;

        Assert.Equal((collapses, keeps), (edge.MayCollapse, edge.MayKeepSource));
        Assert.All(Counting, next => Assert.True(edge.Next.Edge(next)!.Value.MayCollapse));
        Assert.False(edge.Next.Edge(OperatorKind.Select)!.Value.MayCollapse);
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
