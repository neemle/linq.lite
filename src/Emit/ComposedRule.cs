using System.Collections.Generic;

namespace LinqLite.Emit;

// DefaultIfEmpty and Reverse over a where or select: the source's terminals, or a walk, backward over arrays.
internal sealed class ComposedRule : IUnitRule
{
    private static readonly HashSet<TerminalKind> Defaulted =
    [
        TerminalKind.Count, TerminalKind.ToArray, TerminalKind.ToList, TerminalKind.Any, TerminalKind.First,
        TerminalKind.FirstOrDefault, TerminalKind.Last, TerminalKind.LastOrDefault, TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault,
    ];

    private static readonly Dictionary<TerminalKind, TerminalKind> Reversed = new()
    {
        { TerminalKind.Count, TerminalKind.Count },
        { TerminalKind.ToArray, TerminalKind.ToArray },
        { TerminalKind.ToList, TerminalKind.ToList },
        { TerminalKind.Contains, TerminalKind.Contains },
        { TerminalKind.Any, TerminalKind.Last },
        { TerminalKind.First, TerminalKind.Last },
        { TerminalKind.FirstOrDefault, TerminalKind.LastOrDefault },
        { TerminalKind.Last, TerminalKind.First },
        { TerminalKind.LastOrDefault, TerminalKind.FirstOrDefault },
        { TerminalKind.Sum, TerminalKind.ToArray },
        { TerminalKind.Min, TerminalKind.ToArray },
        { TerminalKind.Max, TerminalKind.ToArray },
        { TerminalKind.CountPredicate, TerminalKind.ToArray },
        { TerminalKind.AnyPredicate, TerminalKind.ToArray },
        { TerminalKind.AllPredicate, TerminalKind.ToArray },
        { TerminalKind.FirstPredicate, TerminalKind.ToArray },
        { TerminalKind.FirstOrDefaultPredicate, TerminalKind.ToArray },
        { TerminalKind.LastPredicate, TerminalKind.ToArray },
        { TerminalKind.LastOrDefaultPredicate, TerminalKind.ToArray },
    };

    public static TerminalKind? Asked(UnitState state, TerminalKind terminal)
    {
        if (state.Kind == UnitKind.DefaultedSequence)
        {
            return !DefaultedRoot.Over(state) && Defaulted.Contains(terminal) ? terminal : null;
        }

        if (ReversedRoot.Over(state))
        {
            return null;
        }

        if (terminal == TerminalKind.Any && state.Source!.CheapCount)
        {
            return TerminalKind.Any;
        }

        return Reversed.TryGetValue(terminal, out var asked) ? asked : null;
    }

    public string? ReferenceClass(UnitState state) =>
        state.Kind == UnitKind.DefaultedSequence ? "DefaultIfEmptyIterator" : "ReverseIterator";

    // A where or a select behind DefaultIfEmpty walks its iterator; no other link is read behind it or Reverse.
    public UnitEdge? Next(UnitState state, OperatorKind op) => (state.Kind, op) switch
    {
        (UnitKind.DefaultedSequence, OperatorKind.Where) => new UnitEdge(UnitTable.WhereOver(state)),
        (UnitKind.DefaultedSequence, OperatorKind.Select) => new UnitEdge(UnitTable.EnumerableSelectOver(state)),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal)
    {
        if (ReversedRoot.Over(state))
        {
            return ReversedRoot.Cell(state, terminal);
        }

        if (Presizes(state, terminal))
        {
            return null;
        }

        if (DefaultedRoot.Over(state) && DefaultedRoot.Cell(state, terminal) is { } read)
        {
            return read;
        }

        if (Asked(state, terminal) is { } asked)
        {
            return state.Source!.Cell(asked);
        }

        return state.Kind == UnitKind.DefaultedSequence && UnitRows.Enumerated.TryGetValue(terminal, out var emission)
            ? EmissionWalks.Cell(emission, state.Source!.Walk(TerminalKind.Sum))
            : null;
    }

    // Over a source it can count, System.Linq sizes the dictionary by that count, which a walk does not have.
    private static bool Presizes(UnitState state, TerminalKind terminal) =>
        state is { Kind: UnitKind.DefaultedSequence, Source.CheapCount: true }
        && terminal is TerminalKind.ToDictionary or TerminalKind.ToDictionaryElements;
}
