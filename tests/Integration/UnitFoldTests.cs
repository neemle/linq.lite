using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitFoldTests
{
    private const OperatorKind W = OperatorKind.Where;

    private const OperatorKind S = OperatorKind.Select;

    private const OperatorKind K = OperatorKind.Skip;

    private const OperatorKind T = OperatorKind.Take;

    private const OperatorKind X = OperatorKind.WhereIndexed;

    private const OperatorKind Y = OperatorKind.SelectIndexed;

    public static TheoryData<RootKind, OperatorKind[], UnitKind> AcceptedChains
    {
        get
        {
            var data = new TheoryData<RootKind, OperatorKind[], UnitKind>();
            AddArrayChains(data);
            AddListChains(data);
            AddWindowChains(data, RootKind.Array);
            AddWindowChains(data, RootKind.List);
            AddSkipTakeChains(data, RootKind.Array);
            AddSkipTakeChains(data, RootKind.List);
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
        data.Add(RootKind.Array, [X, S], UnitKind.ArrayIEnumerableSelect);
        data.Add(RootKind.Array, [W, Y, S, S], UnitKind.ArrayIEnumerableSelect);
        data.Add(RootKind.Array, [Y, S, W], UnitKind.ArrayIEnumerableWhere);
        data.Add(RootKind.Array, [Y, S, X], UnitKind.ArrayOpaqueSequence);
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
        data.Add(RootKind.List, [X, S], UnitKind.ListIEnumerableSelect);
        data.Add(RootKind.List, [W, Y, S, S], UnitKind.ListIEnumerableSelect);
        data.Add(RootKind.List, [Y, S, W], UnitKind.ListIEnumerableWhere);
        data.Add(RootKind.List, [Y, S, X], UnitKind.ListOpaqueSequence);
    }

    private static void AddWindowChains(TheoryData<RootKind, OperatorKind[], UnitKind> data, RootKind root)
    {
        data.Add(root, [K, W], UnitKind.IEnumerableWhere);
        data.Add(root, [S, T, W], UnitKind.IEnumerableWhere);
        data.Add(root, [K, S, T, W, W], UnitKind.IEnumerableWhere);
        data.Add(root, [K, W, S], UnitKind.IEnumerableWhereSelect);
        data.Add(root, [S, K, W, S, S], UnitKind.IEnumerableWhereSelect);
        data.Add(root, [T, W, S, W], UnitKind.IEnumerableWhere);
        data.Add(root, [T, W, S, W, S, W, S], UnitKind.IEnumerableWhereSelect);
        data.Add(root, [K, X], UnitKind.OpaqueSequence);
        data.Add(root, [S, T, Y, X], UnitKind.OpaqueSequence);
        data.Add(root, [K, X, W, S, Y], UnitKind.OpaqueSequence);
        data.Add(root, [T, Y, S, S], UnitKind.IEnumerableSelect);
        data.Add(root, [T, Y, S, W], UnitKind.IEnumerableWhere);
    }

    private static void AddSkipTakeChains(TheoryData<RootKind, OperatorKind[], UnitKind> data, RootKind root)
    {
        data.Add(root, [W, K], UnitKind.IEnumerableSkipTake);
        data.Add(root, [W, T], UnitKind.IEnumerableSkipTake);
        data.Add(root, [W, W, S, K, T, K], UnitKind.IEnumerableSkipTake);
        data.Add(root, [W, K, W], UnitKind.IEnumerableWhere);
        data.Add(root, [W, S, T, W, W], UnitKind.IEnumerableWhere);
        data.Add(root, [W, T, W, S], UnitKind.IEnumerableWhereSelect);
        data.Add(root, [W, K, W, S, W], UnitKind.IEnumerableWhere);
        data.Add(root, [S, W, K], UnitKind.IEnumerableSkipTake);
        data.Add(root, [K, W, K], UnitKind.IEnumerableSkipTake);
        data.Add(root, [W, T, W, T], UnitKind.IEnumerableSkipTake);
        data.Add(root, [S, K, W, S, T], UnitKind.IEnumerableSkipTake);
        data.Add(root, [W, T, W, K, W], UnitKind.IEnumerableWhere);
        data.Add(root, [W, K, S], UnitKind.IteratorSelect);
        data.Add(root, [W, T, S, K, S, T], UnitKind.IteratorSelect);
        data.Add(root, [W, K, S, W], UnitKind.IEnumerableWhere);
        data.Add(root, [W, K, S, W, T], UnitKind.IEnumerableSkipTake);
        data.Add(root, [W, K, Y], UnitKind.OpaqueSequence);
        data.Add(root, [W, K, S, X], UnitKind.OpaqueSequence);
        data.Add(root, [W, T, X, W, K], UnitKind.IEnumerableSkipTake);
        data.Add(root, [X, K], UnitKind.IEnumerableSkipTake);
        data.Add(root, [Y, S, T, K], UnitKind.IEnumerableSkipTake);
        data.Add(root, [Y, K, S, T], UnitKind.IteratorSelect);
        data.Add(root, [X, S, K, S], UnitKind.IteratorSelect);
        data.Add(root, [X, T, W, S], UnitKind.IEnumerableWhereSelect);
        data.Add(root, [Y, W, K], UnitKind.IEnumerableSkipTake);
    }

    public static TheoryData<RootKind, int> EverySequence()
    {
        var data = new TheoryData<RootKind, int>();
        foreach (var root in CorpusRoots.All)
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
        var folds = TerminalForms.Tabled.Select(terminal => UnitTable.Fold(root, operators, terminal));
        foreach (var result in folds)
        {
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
            var folds = TerminalForms.Tabled.Select(terminal => UnitTable.Fold(root, operators, terminal));
            foreach (var result in folds)
            {
                Assert.True(result.Accepted, string.Concat(operators.Select(op => op.ToString()[0])));
                Assert.Equal(expected, result.State!.ReferenceClass);
            }
        }
    }

    [Theory]
    [InlineData(RootKind.Array, "WS", "-")]
    [InlineData(RootKind.Array, "SSK", "-")]
    [InlineData(RootKind.Array, "WTK", "-")]
    [InlineData(RootKind.Array, "WKT", "-")]
    [InlineData(RootKind.List, "SKT", "-")]
    [InlineData(RootKind.Array, "WK", "1(- -)")]
    [InlineData(RootKind.Array, "SWK", "2(- -)")]
    [InlineData(RootKind.Array, "WKK", "1,2(- -)")]
    [InlineData(RootKind.List, "SKKK", "1,2,3(- -)")]
    [InlineData(RootKind.List, "SKSK", "1,3(- -)")]
    [InlineData(RootKind.List, "SKSKSK", "1,3,5(- -)")]
    [InlineData(RootKind.Array, "SKWK", "3(- -)")]
    [InlineData(RootKind.List, "SKWK", "1(3(- -) 3(- -))")]
    [InlineData(RootKind.Array, "WKWK", "1(3(- -) 3(- -))")]
    [InlineData(RootKind.Array, "WKWT", "1(- -)")]
    [InlineData(RootKind.List, "SKWT", "1(- -)")]
    [InlineData(RootKind.Array, "WKS", "1(- -)")]
    [InlineData(RootKind.List, "WKSK", "1(3(- -) -)")]
    [InlineData(RootKind.Array, "WSKSKS", "2(4(- -) -)")]
    [InlineData(RootKind.List, "WSKSKS", "2(4(- -) -)")]
    [InlineData(RootKind.Array, "XKK", "-")]
    [InlineData(RootKind.List, "YKSK", "-")]
    [InlineData(RootKind.Array, "YSK", "2(- -)")]
    [InlineData(RootKind.List, "XSKSK", "2(4(- -) -)")]
    [InlineData(RootKind.Array, "XKWK", "3(- -)")]
    [InlineData(RootKind.Array, "WSKTS", "-")]
    [InlineData(RootKind.Array, "WSKSTS", "2(- -)")]
    [InlineData(RootKind.List, "WSKSTS", "2(- -)")]
    [InlineData(RootKind.Array, "WSKSTWT", "-")]
    public void TheEffectivePlanTreeSplitsOnlyWhereTheTwoFoldsDiffer(RootKind root, string chain, string tree)
    {
        Assert.Equal(tree, Written(SkipTree.Of(root, Operators(chain))!));
    }

    [Theory]
    [InlineData(RootKind.Array, "WKWKWK")]
    [InlineData(RootKind.List, "WKWKWK")]
    [InlineData(RootKind.List, "SKWKWK")]
    [InlineData(RootKind.Array, "WKWKWKWK")]
    [InlineData(RootKind.Array, "WKKWKWK")]
    [InlineData(RootKind.Array, "WKSKSK")]
    [InlineData(RootKind.List, "WKSKSK")]
    [InlineData(RootKind.Array, "YSKSKSK")]
    public void AChainWithMoreRunTimeVariantsThanTheBoundSharesItsBodiesAndIsAccepted(RootKind root, string chain)
    {
        var folds = TerminalForms.Tabled
            .Select(terminal => UnitTable.Fold(root, Operators(chain), terminal));

        Assert.Null(SkipTree.Of(root, Operators(chain)));
        Assert.All(folds, result => Assert.True(result.Accepted));
    }

    [Fact]
    public void AVeryLongChainOfWhereAndSkipIsAcceptedWithoutGrowingEveryVariant()
    {
        var chain = string.Concat(Enumerable.Repeat("WK", 32));

        Assert.Null(SkipTree.Of(RootKind.Array, Operators(chain)));
        Assert.True(UnitTable.Fold(RootKind.Array, Operators(chain), TerminalKind.Count).Accepted);
    }

    [Theory]
    [InlineData(RootKind.Array, "SKWKWK")]
    [InlineData(RootKind.Array, "WKWKW")]
    [InlineData(RootKind.Array, "WKWKWTK")]
    [InlineData(RootKind.List, "SKKKSKSKSK")]
    [InlineData(RootKind.Array, "WKSKS")]
    [InlineData(RootKind.List, "WKSKS")]
    [InlineData(RootKind.Array, "XKWKWK")]
    [InlineData(RootKind.List, "XKSKSKWK")]
    public void TheLongestNeighboursOfTheSharedChainsKeepABodyPerVariant(RootKind root, string chain)
    {
        Assert.Equal(2, UnitTable.DeadSkipBound);
        Assert.NotNull(SkipTree.Of(root, Operators(chain)));
        Assert.True(UnitTable.Fold(root, Operators(chain), TerminalKind.Count).Accepted);
    }

    private static OperatorKind[] Operators(string chain) =>
        [.. chain.Select(letter => letter switch { 'W' => W, 'S' => S, 'K' => K, 'X' => X, 'Y' => Y, _ => T })];

    private static string Written(SkipTree tree) => tree.Splits
        ? string.Join(",", tree.Run) + "(" + Written(tree.Dead!) + " " + Written(tree.Live!) + ")"
        : "-";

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
        foreach (var state in TableStates.All)
        {
            foreach (var next in Enum.GetValues<OperatorKind>().Select(op => state.Next(op)).OfType<UnitState>())
            {
                Assert.Same(Root(state), Root(next));
            }
        }
    }

    private static UnitState Root(UnitState state) => state.Source is not null ? Root(state.Source)
        : state.Name.StartsWith("Array", StringComparison.Ordinal) ? UnitTable.ArrayRoot
        : UnitTable.ListRoot;

    [Theory]
    [InlineData(RootKind.Array, "Arra")]
    [InlineData(RootKind.List, "List")]
    public void EachRootReachesTheStatesOfItsOwnFamilyAndNoOther(RootKind root, string family)
    {
        var reached = StatePaths.Rows(root);

        var start = UnitTable.Start(root);
        var own = UnitTable.States.Where(state => state.Name.StartsWith(family, StringComparison.Ordinal))
            .Concat(TableStates.All.Where(state => state.Source is not null && Root(state) == start));
        Assert.All(reached, state => Assert.Same(start, Root(state)));
        Assert.Equal(own.Select(Row).Order(), reached.Select(Row).Distinct().Order());
    }

    private static string Row(UnitState state) => state.Row;

    [Fact]
    public void EachTerminalHasItsOwnEmission()
    {
        foreach (var state in UnitTable.States.Where(state => state.ReferenceClass is not null))
        {
            var emissions = TerminalForms.Tabled.Select(t => state.Answer(t)).ToList();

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
            // The overload of ToDictionary over pairs and tuples is one walk with the selecting one.
            Assert.Equal(
                ["ToDictionary,ToDictionaryElements"],
                TerminalForms.Tabled.GroupBy(state.Answer).Where(shared => shared.Count() > 1)
                    .Select(shared => string.Join(",", shared)));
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
        Assert.All(
            new[] { RootKind.Array, RootKind.List },
            root => Assert.Equal(
                "IEnumerableSelectIterator",
                UnitTable.Start(root).Next(X)!.Next(S)!.ReferenceClass));
    }
}
