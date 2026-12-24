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
            current = ArgumentSlots.Counts(op) ? Cut(current, op, counts[slot++]) : Linked(current, op);
            if (current is int[] { Length: 0 })
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<int> Cut(IEnumerable<int> source, OperatorKind op, int count) => op switch
    {
        OperatorKind.Skip => source.Skip(count),
        OperatorKind.TakeRange => source.Take(SlotValues.Cut(count)),
        _ => source.Take(count),
    };

    private static IEnumerable<int> Linked(IEnumerable<int> source, OperatorKind op) => op switch
    {
        OperatorKind.SelectIndexed => source.Select((_, _) => 0),
        OperatorKind.WhereIndexed => source.Where((_, _) => true),
        OperatorKind.Select => source.Select(_ => 0),
        _ => source.Where(_ => true),
    };
}
