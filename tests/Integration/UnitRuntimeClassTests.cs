using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitRuntimeClassTests
{
    private const int Depth = 6;

    [Fact]
    public void EveryPrefixOfEveryChainBuildsTheClassTheTableNames()
    {
        Assert.False(
            AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var optimized) && optimized,
            "size-optimised Linq is on: it builds other classes than the table names");

        var reached = new HashSet<UnitKind>();
        var exercised = new HashSet<(UnitKind, OperatorKind)>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            foreach (var chain in Chains())
            {
                Walk(root, chain, reached, exercised);
            }
        }

        AssertCovered(reached, exercised);
    }

    private static void Walk(
        RootKind root, OperatorKind[] chain, HashSet<UnitKind> reached, HashSet<(UnitKind, OperatorKind)> exercised)
    {
        var built = Source(root);
        var state = UnitTable.Start(root);
        Assert.True(
            state.ReferenceClass is null,
            $"{root} chain {string.Join('.', chain)}, prefix empty: "
            + $"expected {state.ReferenceClass}, built {built.GetType().Name.Split('`')[0]}");
        reached.Add(state.Kind);
        for (var link = 0; link < chain.Length; link++)
        {
            built = Link(built, chain[link]);
            exercised.Add((state.Kind, chain[link]));
            var next = state.Next(chain[link]);
            var actual = built.GetType().Name.Split('`')[0];
            if (Expected(next, actual) is { } expected)
            {
                Assert.Fail(
                    $"{root} chain {string.Join('.', chain)}, prefix {string.Join('.', chain[..(link + 1)])}: "
                    + $"expected {expected}, built {actual}");
            }

            if (next is null)
            {
                return;
            }

            state = next;
            reached.Add(state.Kind);
        }
    }

    private static string? Expected(UnitState? next, string actual)
    {
        if (next is null)
        {
            return UnitTable.States.Any(state => state.ReferenceClass == actual) ? "the table refuses this link" : null;
        }

        return next.ReferenceClass == actual ? null : next.ReferenceClass ?? "a state without a class";
    }

    private static void AssertCovered(HashSet<UnitKind> reached, HashSet<(UnitKind, OperatorKind)> exercised)
    {
        var states = UnitTable.States.Select(state => state.Kind).ToList();
        var pairs = states.SelectMany(kind => Enum.GetValues<OperatorKind>().Select(op => (kind, op)));
        var missing = states.Except(reached).Select(kind => $"state {kind}")
            .Concat(pairs.Except(exercised).Select(pair => $"pair {pair}"))
            .ToList();

        Assert.True(missing.Count == 0, $"not covered: {string.Join(", ", missing)}");
    }

    private static List<OperatorKind[]> Chains()
    {
        List<OperatorKind[]> chains = [];
        List<OperatorKind[]> open = [[]];
        for (var length = 0; length < Depth; length++)
        {
            var extended = open.SelectMany(Extended).ToList();
            open = [.. extended.Where(Held)];
            chains.AddRange(length == Depth - 1 ? extended : extended.Where(chain => !Held(chain)));
        }

        return chains;
    }

    private static bool Held(OperatorKind[] chain) => Enum.GetValues<RootKind>().Any(root => Holds(root, chain));

    private static bool Holds(RootKind root, OperatorKind[] chain) =>
        chain.Aggregate((UnitState?)UnitTable.Start(root), (state, op) => state?.Next(op)) is not null;

    private static IEnumerable<OperatorKind[]> Extended(OperatorKind[] chain) =>
        Enum.GetValues<OperatorKind>().Select(op => (OperatorKind[])[.. chain, op]);

    private static IEnumerable<int> Source(RootKind root) => root switch
    {
        RootKind.Array => new[] { 1, 2, 3 },
        RootKind.List => new List<int> { 1, 2, 3 },
        _ => throw new ArgumentOutOfRangeException(nameof(root), root, "the probe cannot build this root"),
    };

    private static IEnumerable<int> Link(IEnumerable<int> source, OperatorKind op) => op switch
    {
        OperatorKind.Where => source.Where(x => x > 0),
        OperatorKind.Select => source.Select(x => x),
        OperatorKind.Skip => source.Skip(1),
        OperatorKind.Take => source.Take(2),
        OperatorKind.Append => source.Append(1),
        OperatorKind.Prepend => source.Prepend(1),
        OperatorKind.Concat => source.Concat([1]),
        _ => throw new ArgumentOutOfRangeException(nameof(op), op, "the probe cannot build this operator"),
    };
}
