using LinqLite.Emit;

namespace LinqLite.Oracle;

// Counts are swept inside one row, so it takes several outcomes; the sweep lambdas keep the class of every link.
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
        path.Any(ArgumentSlots.Counts)
        && path.All(op => ArgumentSlots.Counts(op) || OperatorTraits.Maps(op) || OperatorTraits.Filters(op));

    private static bool Collapses(ChainSpec chain, IReadOnlyList<int> counts)
    {
        var values = chain.Entry.Values ?? [];
        IEnumerable<int> current = chain.Root == RootKind.Array ? values.ToArray() : values.ToList();
        var slot = 0;
        foreach (var op in chain.Operators)
        {
            current = op == OperatorKind.SelectIndexed ? current.Select((_, _) => 0)
                : op == OperatorKind.WhereIndexed ? current.Where((_, _) => true)
                : OperatorTraits.Maps(op) ? current.Select(_ => 0)
                : OperatorTraits.Filters(op) ? current.Where(_ => true)
                : op == OperatorKind.Skip ? current.Skip(counts[slot++])
                : op == OperatorKind.TakeRange ? current.Take(SlotValues.Cut(counts[slot++]))
                : current.Take(counts[slot++]);
            if (current is int[] { Length: 0 })
            {
                return true;
            }
        }

        return false;
    }
}
