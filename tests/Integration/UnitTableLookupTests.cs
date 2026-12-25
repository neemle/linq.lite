using LinqLite.Emit;
using LinqLite.Oracle;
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
        foreach (var root in CorpusRoots.All)
        {
            data.Add(root);
        }

        return data;
    }

    private static readonly UnitKind[] Structural =
    [
        UnitKind.IListSkipTake, UnitKind.IListSkipTakeSelect, UnitKind.IEnumerableWhere,
        UnitKind.IEnumerableWhereSelect, UnitKind.AppendPrepend1, UnitKind.IEnumerableSkipTake,
        UnitKind.IteratorSelect, UnitKind.Concat2, UnitKind.OpaqueSequence, UnitKind.IEnumerableSelect,
        UnitKind.AppendPrependN, UnitKind.ConcatN, UnitKind.DistinctSequence, UnitKind.DistinctSelect,
        UnitKind.SelectManySequence, UnitKind.SelectManySelect, UnitKind.DefaultedSequence, UnitKind.ReversedSequence,
        UnitKind.RangeRoot, UnitKind.RangeSelect, UnitKind.RepeatRoot, UnitKind.Ordered,
        UnitKind.GroupedSequence, UnitKind.TakenSequence,
    ];

    [Fact]
    public void TheFlatStatesAreEveryKindButTheStructuralOnesInOrder()
    {
        Assert.Equal(
            Enum.GetValues<UnitKind>().Except(Structural),
            UnitTable.States.Concat(UnitTable.CollectionStates).Select(state => state.Kind));
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void SkipAndTakeLeadFromABareRootToItsWindowAndStayThere(RootKind root)
    {
        var start = UnitTable.Start(root);

        foreach (var window in Counting.Select(op => start.Next(op)!))
        {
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
    public void WhereAfterAWindowNestsAsTheReferenceNestsAndACountStandsOverEachState(RootKind root)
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
                AssertASkipTakeStandsOver(state);
                Assert.All(Held, op => Assert.False(state.MayCollapse(op)));
            });
        }
    }

    private static void AssertASkipTakeStandsOver(UnitState source)
    {
        var skip = source.Edge(OperatorKind.Skip)!.Value;
        var take = source.Edge(OperatorKind.Take)!.Value;

        Assert.Equal((UnitKind.IEnumerableSkipTake, source), (skip.Next.Kind, skip.Next.Source));
        Assert.Equal((UnitKind.IEnumerableSkipTake, source), (take.Next.Kind, take.Next.Source));
        Assert.NotSame(skip.Next, take.Next);
        Assert.Equal((false, true, true), (skip.MayCollapse, skip.MayKeepSource, skip.SplitsAnswers));
        Assert.Equal((true, false, false), (take.MayCollapse, take.MayKeepSource, take.SplitsAnswers));
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void AStateOfWhereOverAWindowEnumeratesAsTheFlatEnumerableWhereDoes(RootKind root)
    {
        var where = UnitTable.Start(root).Next(OperatorKind.Skip)!.Next(OperatorKind.Where)!;
        var states = new[] { where, where.Next(OperatorKind.Select)! };
        var walk = root == RootKind.Array ? WalkForm.Array : WalkForm.LiveIndex;

        foreach (var terminal in TerminalForms.Tabled)
        {
            Assert.All(states, state => Assert.Equal(
                (UnitTable.ArrayIEnumerableWhere.Answer(terminal), walk),
                (state.Answer(terminal), state.Walk(terminal))));
        }
    }

    [Fact]
    public void EveryFlatStateTakesSkipAndTake() =>
        Assert.All(UnitTable.States, state => Assert.All(Counting, op => Assert.NotNull(state.Next(op))));

    [Theory]
    [MemberData(nameof(Roots))]
    public void ASkipBehindAnIndexLinkIsALinkForEveryCountAndBehindASelectOfItNotForZero(RootKind root)
    {
        var sequence = UnitTable.Start(root).Next(OperatorKind.WhereIndexed)!;
        var skip = sequence.Edge(OperatorKind.Skip)!.Value;
        var take = sequence.Edge(OperatorKind.Take)!.Value;

        Assert.Equal((UnitKind.IEnumerableSkipTake, sequence), (skip.Next.Kind, skip.Next.Source));
        Assert.Equal((false, false, false), (skip.MayCollapse, skip.MayKeepSource, skip.SplitsAnswers));
        Assert.Equal((true, false, false), (take.MayCollapse, take.MayKeepSource, take.SplitsAnswers));
        Assert.Same(take.Next, skip.Next.Next(OperatorKind.Take));
        AssertASkipTakeStandsOver(sequence.Next(OperatorKind.Select)!);
        var walk = root == RootKind.Array ? WalkForm.Array : WalkForm.Enumerator;
        Assert.All(
            TerminalForms.Tabled,
            terminal => Assert.Equal((walk, walk), (skip.Next.Walk(terminal), take.Next.Walk(terminal))));
    }

    private static UnitState[] FilteredStates() =>
    [
        UnitTable.ArrayWhere, UnitTable.ListWhere, UnitTable.ArrayWhereSelect, UnitTable.ListWhereSelect,
        UnitTable.ArrayIEnumerableWhere, UnitTable.ListIEnumerableWhere, UnitTable.ArrayIEnumerableWhereSelect,
        UnitTable.ListIEnumerableWhereSelect,
    ];

    [Fact]
    public void SkipLeadsFromAWhereStateToTheUnboundedSkipTakeAndTakeToTheBoundedOne()
    {
        foreach (var source in FilteredStates())
        {
            var open = source.Next(OperatorKind.Skip)!;
            var bounded = source.Next(OperatorKind.Take)!;

            Assert.Equal((UnitKind.IEnumerableSkipTake, source), (open.Kind, open.Source));
            Assert.Equal((UnitKind.IEnumerableSkipTake, source), (bounded.Kind, bounded.Source));
            Assert.Equal("IEnumerableSkipTake[" + source.Kind + "]", open.Name);
            Assert.Equal("IEnumerableSkipTake(bounded=1)[" + source.Kind + "]", bounded.Name);
            Assert.Same(open, open.Next(OperatorKind.Skip));
            Assert.Same(bounded, open.Next(OperatorKind.Take));
            Assert.All(Counting, op => Assert.Same(bounded, bounded.Next(op)));
            // A Select stays glued to either, as System.Linq's IteratorSelectIterator over its skip-take (LINQ-252).
            Assert.All([open, bounded], part =>
            {
                var glued = part.Next(OperatorKind.Select)!;
                Assert.Equal((UnitKind.IteratorSelect, part), (glued.Kind, glued.Source));
            });
        }
    }

    [Fact]
    public void ACountAfterAWhereStateSaysWhetherItCanGiveTheEmptyArrayTheSourceOrASecondBody()
    {
        foreach (var source in FilteredStates())
        {
            var skip = source.Edge(OperatorKind.Skip)!.Value;
            var take = source.Edge(OperatorKind.Take)!.Value;
            var bounded = take.Next;

            Assert.Equal((false, true, true), (skip.MayCollapse, skip.MayKeepSource, skip.SplitsAnswers));
            Assert.Equal((true, false, false), (take.MayCollapse, take.MayKeepSource, take.SplitsAnswers));
            Assert.False(skip.Next.MayCollapse(OperatorKind.Skip));
            Assert.True(skip.Next.MayCollapse(OperatorKind.Take));
            Assert.All(Counting, op => Assert.True(bounded.MayCollapse(op)));
        }

        Assert.True(UnitTable.ListSelect.Edge(OperatorKind.Skip)!.Value.SplitsAnswers);
        Assert.False(UnitTable.ArraySelect.Edge(OperatorKind.Skip)!.Value.SplitsAnswers);
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void AWhereAfterASkipTakeEnumeratesItAndACountStandsOverEachState(RootKind root)
    {
        var source = UnitTable.Start(root).Next(OperatorKind.Where)!;
        var walk = root == RootKind.Array ? WalkForm.Array : WalkForm.Enumerator;

        foreach (var part in Counting.Select(op => source.Next(op)!))
        {
            var where = part.Next(OperatorKind.Where)!;
            var selected = where.Next(OperatorKind.Select)!;

            Assert.Equal((UnitKind.IEnumerableWhere, part), (where.Kind, where.Source));
            Assert.Equal((UnitKind.IEnumerableWhereSelect, part), (selected.Kind, selected.Source));
            Assert.All([where, selected], AssertASkipTakeStandsOver);
            foreach (var terminal in TerminalForms.Tabled)
            {
                Assert.All([where, selected], state => Assert.Equal(
                    (UnitTable.ArrayIEnumerableWhere.Answer(terminal), walk),
                    (state.Answer(terminal), state.Walk(terminal))));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void ASelectOverASkipTakeStaysGluedToItAndForwardsItsCounts(RootKind root)
    {
        var source = UnitTable.Start(root).Next(OperatorKind.Where)!;

        foreach (var part in Counting.Select(op => source.Next(op)!))
        {
            var glued = part.Next(OperatorKind.Select)!;
            var where = glued.Next(OperatorKind.Where)!;

            Assert.Equal((UnitKind.IteratorSelect, part), (glued.Kind, glued.Source));
            Assert.Equal("IteratorSelectIterator", glued.ReferenceClass);
            Assert.Same(glued, glued.Next(OperatorKind.Select));
            Assert.Equal((UnitKind.IEnumerableWhere, glued), (where.Kind, where.Source));
            Assert.All(Counting, op => AssertForwarded(part, glued, op));
        }
    }

    private static void AssertForwarded(UnitState part, UnitState glued, OperatorKind op)
    {
        var below = part.Edge(op)!.Value;
        var edge = glued.Edge(op)!.Value;

        Assert.Equal((UnitKind.IteratorSelect, below.Next), (edge.Next.Kind, edge.Next.Source));
        Assert.Equal((below.MayCollapse, false, false), (edge.MayCollapse, edge.MayKeepSource, edge.SplitsAnswers));
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void ASelectOverASkipTakeAsksWhereTheSkipTakeDoesAndForTheLastElement(RootKind root)
    {
        var source = UnitTable.Start(root).Next(OperatorKind.Where)!;
        TerminalKind[] asked =
        [
            TerminalKind.Any, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.ElementAt,
            TerminalKind.ElementAtOrDefault, TerminalKind.Last, TerminalKind.LastOrDefault,
        ];

        foreach (var part in Counting.Select(op => source.Next(op)!))
        {
            var glued = part.Next(OperatorKind.Select)!;
            foreach (var terminal in asked)
            {
                Assert.Equal("IteratorSelect" + terminal, glued.Answer(terminal).ToString());
                Assert.Equal(part.Walk(terminal), glued.Walk(terminal));
            }

            foreach (var terminal in TerminalForms.Tabled.Except(asked))
            {
                Assert.Equal(
                    (UnitTable.ArrayIEnumerableWhere.Answer(terminal), part.Walk(TerminalKind.Sum)),
                    (glued.Answer(terminal), glued.Walk(terminal)));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void ASkipTakeAsksTheSourceClassOnlyWhereTheReferenceDoes(RootKind root)
    {
        var source = UnitTable.Start(root).Next(OperatorKind.Where)!;
        var open = source.Next(OperatorKind.Skip)!;
        var bounded = source.Next(OperatorKind.Take)!;
        var span = root == RootKind.Array ? WalkForm.Array : WalkForm.Span;
        var pulled = root == RootKind.Array ? WalkForm.Array : WalkForm.Enumerator;
        TerminalKind[] asked =
        [
            TerminalKind.Any, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.ElementAt,
            TerminalKind.ElementAtOrDefault,
        ];

        Assert.Equal((TerminalEmission.SkipTakeCount, span), (open.Answer(TerminalKind.Count), open.Walk(
            TerminalKind.Count)));
        Assert.Equal((TerminalEmission.FusedCount, pulled), (bounded.Answer(TerminalKind.Count), bounded.Walk(
            TerminalKind.Count)));
        foreach (var state in new[] { open, bounded })
        {
            foreach (var terminal in TerminalForms.Tabled.Where(kind => kind != TerminalKind.Count))
            {
                Assert.Equal(asked.Contains(terminal) ? span : pulled, state.Walk(terminal));
            }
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
        OperatorKind[] held = [.. Held, OperatorKind.WhereIndexed, OperatorKind.SelectIndexed];
        foreach (var state in UnitTable.States)
        {
            foreach (var next in held.Select(op => state.Next(op)))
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
            foreach (var terminal in TerminalForms.Tabled)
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
