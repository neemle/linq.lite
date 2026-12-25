using System.Collections.Generic;

namespace LinqLite.Emit;

// DefaultIfEmpty and Reverse over a where or select state: each terminal is one of the source's, or a plain walk.
// Behind Reverse a walking terminal walks the source's array backward; over a bare root it is ReversedRoot's.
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
            return Defaulted.Contains(terminal) ? terminal : null;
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

    public UnitEdge? Next(UnitState state, OperatorKind op) => null;

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal)
    {
        if (ReversedRoot.Over(state))
        {
            return ReversedRoot.Cell(state, terminal);
        }

        if (Asked(state, terminal) is { } asked)
        {
            return state.Source!.Cell(asked);
        }

        return state.Kind == UnitKind.DefaultedSequence && terminal != TerminalKind.Contains
            && UnitRows.Enumerated.TryGetValue(terminal, out var emission)
            ? EmissionWalks.Cell(emission, state.Source!.Walk(TerminalKind.Sum))
            : null;
    }
}
