using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitFoldTests
{
    private const OperatorKind W = OperatorKind.Where;

    private const OperatorKind S = OperatorKind.Select;

    public static TheoryData<RootKind, OperatorKind[], UnitKind> AcceptedChains
    {
        get
        {
            var data = new TheoryData<RootKind, OperatorKind[], UnitKind>();
            AddArrayChains(data);
            AddListChains(data);
            return data;
        }
    }

    private static readonly Dictionary<(string Class, OperatorKind Op), string> Upstream = new()
    {
        [("root", W)] = "WhereIterator",
        [("root", S)] = "SelectIterator",
        [("WhereIterator", W)] = "WhereIterator",
        [("WhereIterator", S)] = "WhereSelectIterator",
        [("SelectIterator", W)] = "IEnumerableWhereIterator",
        [("SelectIterator", S)] = "SelectIterator",
        [("WhereSelectIterator", W)] = "IEnumerableWhereIterator",
        [("WhereSelectIterator", S)] = "WhereSelectIterator",
        [("IEnumerableWhereIterator", W)] = "IEnumerableWhereIterator",
        [("IEnumerableWhereIterator", S)] = "IEnumerableWhereSelectIterator",
        [("IEnumerableWhereSelectIterator", W)] = "IEnumerableWhereIterator",
        [("IEnumerableWhereSelectIterator", S)] = "IEnumerableWhereSelectIterator",
    };

    private static void AddArrayChains(TheoryData<RootKind, OperatorKind[], UnitKind> data)
    {
        data.Add(RootKind.Array, [W], UnitKind.ArrayWhere);
        data.Add(RootKind.Array, [S], UnitKind.ArraySelect);
        data.Add(RootKind.Array, [W, S], UnitKind.ArrayWhereSelect);
        data.Add(RootKind.Array, [W, W], UnitKind.ArrayWhere);
        data.Add(RootKind.Array, [S, S], UnitKind.ArraySelect);
        data.Add(RootKind.Array, [W, S, S], UnitKind.ArrayWhereSelect);
        data.Add(RootKind.Array, [S, W], UnitKind.ArrayIEnumerableWhere);
        data.Add(RootKind.Array, [W, S, W], UnitKind.ArrayIEnumerableWhere);
        data.Add(RootKind.Array, [S, S, W], UnitKind.ArrayIEnumerableWhere);
        data.Add(RootKind.Array, [S, W, W], UnitKind.ArrayIEnumerableWhere);
        data.Add(RootKind.Array, [S, W, S], UnitKind.ArrayIEnumerableWhereSelect);
        data.Add(RootKind.Array, [S, W, S, S], UnitKind.ArrayIEnumerableWhereSelect);
        data.Add(RootKind.Array, [W, S, W, S], UnitKind.ArrayIEnumerableWhereSelect);
        data.Add(RootKind.Array, [S, W, S, W], UnitKind.ArrayIEnumerableWhere);
    }

    private static void AddListChains(TheoryData<RootKind, OperatorKind[], UnitKind> data)
    {
        data.Add(RootKind.List, [W], UnitKind.ListWhere);
        data.Add(RootKind.List, [S], UnitKind.ListSelect);
        data.Add(RootKind.List, [W, S], UnitKind.ListWhereSelect);
        data.Add(RootKind.List, [W, W], UnitKind.ListWhere);
        data.Add(RootKind.List, [S, S], UnitKind.ListSelect);
        data.Add(RootKind.List, [W, S, S], UnitKind.ListWhereSelect);
        data.Add(RootKind.List, [S, W], UnitKind.ListIEnumerableWhere);
        data.Add(RootKind.List, [W, S, W], UnitKind.ListIEnumerableWhere);
        data.Add(RootKind.List, [S, S, W], UnitKind.ListIEnumerableWhere);
        data.Add(RootKind.List, [S, W, W], UnitKind.ListIEnumerableWhere);
        data.Add(RootKind.List, [S, W, S], UnitKind.ListIEnumerableWhereSelect);
        data.Add(RootKind.List, [S, W, S, S], UnitKind.ListIEnumerableWhereSelect);
        data.Add(RootKind.List, [W, S, W, S], UnitKind.ListIEnumerableWhereSelect);
        data.Add(RootKind.List, [S, W, S, W], UnitKind.ListIEnumerableWhere);
    }

    public static TheoryData<RootKind, int> EverySequence()
    {
        var data = new TheoryData<RootKind, int>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            for (var length = 1; length <= 6; length++)
            {
                data.Add(root, length);
            }
        }

        return data;
    }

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
    [MemberData(nameof(EverySequence))]
    public void EverySequenceOfWhereAndSelectFoldsToTheClassTheReferenceBuilds(RootKind root, int length)
    {
        var prefix = root == RootKind.Array ? "Array" : "List";
        for (var bits = 0; bits < 1 << length; bits++)
        {
            var operators = Enumerable.Range(0, length).Select(i => (bits >> i & 1) == 0 ? W : S).ToArray();
            var built = operators.Aggregate("root", (current, op) => Upstream[(current, op)]);
            var expected = built.StartsWith("IEnumerable", StringComparison.Ordinal) ? built : prefix + built;
            foreach (var terminal in Enum.GetValues<TerminalKind>())
            {
                var result = UnitTable.Fold(root, operators, terminal);

                Assert.True(result.Accepted, string.Concat(operators.Select(op => op.ToString()[0])));
                Assert.Equal(expected, result.State!.ReferenceClass);
            }
        }
    }

    [Theory]
    [InlineData(RootKind.Array, TerminalKind.Count)]
    [InlineData(RootKind.Array, TerminalKind.Sum)]
    [InlineData(RootKind.Array, TerminalKind.ToList)]
    [InlineData(RootKind.List, TerminalKind.Count)]
    [InlineData(RootKind.List, TerminalKind.Sum)]
    [InlineData(RootKind.List, TerminalKind.ToList)]
    [InlineData(RootKind.Array, TerminalKind.CountPredicate)]
    [InlineData(RootKind.List, TerminalKind.CountPredicate)]
    [InlineData(RootKind.Array, TerminalKind.AnyPredicate)]
    [InlineData(RootKind.List, TerminalKind.AnyPredicate)]
    [InlineData(RootKind.Array, TerminalKind.AllPredicate)]
    [InlineData(RootKind.List, TerminalKind.AllPredicate)]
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

    [Theory]
    [InlineData(RootKind.Array, "Arra")]
    [InlineData(RootKind.List, "List")]
    public void EachRootReachesTheStatesOfItsOwnFamilyAndNoOther(RootKind root, string family)
    {
        var reached = new HashSet<UnitState> { UnitTable.Start(root) };
        var queue = new Queue<UnitState>(reached);
        while (queue.Count > 0)
        {
            foreach (var op in Enum.GetValues<OperatorKind>())
            {
                if (queue.Peek().Next(op) is { } next && reached.Add(next))
                {
                    queue.Enqueue(next);
                }
            }

            queue.Dequeue();
        }

        var own = UnitTable.States.Where(state => state.Name.StartsWith(family, StringComparison.Ordinal));
        Assert.Equal(own, reached.OrderBy(state => state.Kind));
    }

    [Fact]
    public void EachTerminalHasItsOwnEmission()
    {
        foreach (var state in UnitTable.States.Where(state => state.ReferenceClass is not null))
        {
            var emissions = Enum.GetValues<TerminalKind>().Select(t => state.Answer(t)).ToList();

            TerminalEmission[] expected =
            [
                TerminalEmission.FusedCount,
                TerminalEmission.FusedSum,
                TerminalEmission.FusedToList,
                TerminalEmission.FusedCountPredicate,
                TerminalEmission.FusedAnyPredicate,
                TerminalEmission.FusedAllPredicate,
            ];
            Assert.Equal(expected, emissions.Take(expected.Length).Select(e => e!.Value));
            Assert.All(emissions, emission => Assert.NotNull(emission));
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
        Assert.Equal("IEnumerableWhereIterator", UnitTable.ArrayIEnumerableWhere.ReferenceClass);
        Assert.Equal("IEnumerableWhereSelectIterator", UnitTable.ArrayIEnumerableWhereSelect.ReferenceClass);
        Assert.Null(UnitTable.ListRoot.ReferenceClass);
        Assert.Equal("ListWhereIterator", UnitTable.ListWhere.ReferenceClass);
        Assert.Equal("ListSelectIterator", UnitTable.ListSelect.ReferenceClass);
        Assert.Equal("ListWhereSelectIterator", UnitTable.ListWhereSelect.ReferenceClass);
        Assert.Equal("IEnumerableWhereIterator", UnitTable.ListIEnumerableWhere.ReferenceClass);
        Assert.Equal("IEnumerableWhereSelectIterator", UnitTable.ListIEnumerableWhereSelect.ReferenceClass);
    }
}
