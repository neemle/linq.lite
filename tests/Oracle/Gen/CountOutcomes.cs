using LinqLite.Emit;

namespace LinqLite.Oracle;

// Counts are swept inside one row, so it takes several outcomes; a sweep selector keeps the class and the length.
internal static class CountOutcomes
{
    public static IEnumerable<bool> Possible(UnitState start, IReadOnlyList<OperatorKind> path)
    {
        if (!Counted(path))
        {
            yield break;
        }

        yield return false;
        var state = start;
        var collapsible = false;
        foreach (var op in path)
        {
            collapsible |= state.MayCollapse(op);
            state = state.Next(op)!;
        }

        if (collapsible)
        {
            yield return true;
        }
    }

    public static IEnumerable<bool> Reached(ChainSpec chain) =>
        Counted(chain.Operators)
            ? ArgumentSlots.Tuples(chain.Shape, chain.Entry).Select(counts => Collapses(chain, counts)).Distinct()
            : [];

    private static bool Counted(IReadOnlyList<OperatorKind> path) =>
        path.Any(ArgumentSlots.Holds) && path.All(op => ArgumentSlots.Holds(op) || op == OperatorKind.Select);

    private static bool Collapses(ChainSpec chain, IReadOnlyList<int> counts)
    {
        var values = chain.Entry.Values ?? [];
        IEnumerable<int> current = chain.Root == RootKind.Array ? values.ToArray() : values.ToList();
        var slot = 0;
        foreach (var op in chain.Operators)
        {
            current = op == OperatorKind.Select ? current.Select(value => value)
                : op == OperatorKind.Skip ? current.Skip(counts[slot++])
                : current.Take(counts[slot++]);
            if (current is int[] { Length: 0 })
            {
                return true;
            }
        }

        return false;
    }
}
