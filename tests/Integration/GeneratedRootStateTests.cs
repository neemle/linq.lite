using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GeneratedRootStateTests
{
    public static TheoryData<RootKind> Roots => [.. RootTraits.Generators];

    [Theory]
    [MemberData(nameof(Roots))]
    public void EveryStateOfAGeneratedRootIsTheClassSystemLinqBuilds(RootKind root)
    {
        foreach (var (state, path) in StatePaths.From(UnitTable.Start(root)))
        {
            var built = path.Aggregate(Called(root, 3), Link);

            var name = built.GetType().Name.Split('`')[0];
            if (state.Kind == UnitKind.OpaqueSequence)
            {
                Assert.Null(state.ReferenceClass);
                Assert.StartsWith("<", name, StringComparison.Ordinal);
            }
            else
            {
                Assert.Equal(state.ReferenceClass, name);
            }
        }
    }

    // A Skip or Take that only narrows a state leaves it standing, so no path above is walked through one.
    [Theory]
    [MemberData(nameof(Roots))]
    public void AStateASkipOrATakeLeavesStandingIsStillTheClassSystemLinqBuilds(RootKind root)
    {
        var start = UnitTable.Start(root);
        var selected = start.Next(OperatorKind.Select)!;
        var narrowed = new HashSet<(UnitState, OperatorKind)>();
        foreach (var (state, path) in StatePaths.From(start))
        {
            foreach (var op in new[] { OperatorKind.Skip, OperatorKind.Take })
            {
                if (state.Next(op) != state)
                {
                    continue;
                }

                var built = Link(path.Aggregate(Called(root, 40), Link), op);

                Assert.Equal(state.ReferenceClass, built.GetType().Name.Split('`')[0]);
                narrowed.Add((state, op));
            }
        }

        Assert.Contains((start, OperatorKind.Skip), narrowed);
        Assert.Contains((start, OperatorKind.Take), narrowed);
        Assert.Contains((selected, OperatorKind.Skip), narrowed);
        Assert.Contains((selected, OperatorKind.Take), narrowed);
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void NoCellOfAGeneratedRootWalksAnArrayOrASpan(RootKind root)
    {
        foreach (var state in StatePaths.From(UnitTable.Start(root)).Keys)
        {
            foreach (var kind in Enum.GetValues<TerminalKind>().Where(kind => state.Answer(kind) is not null))
            {
                Assert.True(state.Walk(kind) is not (WalkForm.Array or WalkForm.Span), state.Name + "." + kind);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void AStateOfAGeneratedRootStandsOnItAlone(RootKind root)
    {
        var start = UnitTable.Start(root);

        Assert.True(RootTraits.Generated(root));
        Assert.All(StatePaths.From(start).Keys, state => Assert.StartsWith(
            root.ToString(), Bottom(state).Kind.ToString(), StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void AWrapperReadsABareGeneratedRootAsACollectionAndASelectOverItByItsCount(RootKind root)
    {
        var start = UnitTable.Start(root);
        var selected = start.Next(OperatorKind.Select)!;

        Assert.True(start.IsCollection);
        Assert.False(selected.IsCollection);
        Assert.True(selected.CheapCount);
        Assert.False(start.Next(OperatorKind.Where)!.CheapCount);
        Assert.Null(start.Next(OperatorKind.TakeRange));
        Assert.True(start.Next(OperatorKind.Append)!.HoldsOnlyCollections);
        Assert.False(selected.Next(OperatorKind.Concat)!.HoldsOnlyCollections);
    }

    private static UnitState Bottom(UnitState state) => state.Source is { } source ? Bottom(source) : state;

    private static IEnumerable<int> Called(RootKind root, int count) => root switch
    {
        RootKind.Range => Enumerable.Range(1, count),
        RootKind.Repeat => Enumerable.Repeat(1, count),
        _ => throw new ArgumentOutOfRangeException(nameof(root), root, "the test cannot call this root"),
    };

    private static IEnumerable<int> Link(IEnumerable<int> source, OperatorKind op) => op switch
    {
        OperatorKind.Where => source.Where(x => x > 0),
        OperatorKind.Select => source.Select(x => x + 1),
        OperatorKind.Skip => source.Skip(1),
        OperatorKind.Take => source.Take(2),
        OperatorKind.Append => source.Append(1),
        OperatorKind.Prepend => source.Prepend(1),
        OperatorKind.Concat => source.Concat(new[] { 1 }),
        OperatorKind.WhereIndexed => source.Where((x, at) => x > at),
        OperatorKind.SelectIndexed => source.Select((x, at) => x + at),
        _ => throw new ArgumentOutOfRangeException(nameof(op), op, "the test cannot build this link"),
    };
}
