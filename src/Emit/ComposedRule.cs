using System.Collections.Generic;

namespace LinqLite.Emit;

// DefaultIfEmpty and Reverse over a where or select state: each terminal is one of the source's, or a plain walk.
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
    };

    // The source's terminal that answers this one, or none where the walk itself answers or nothing does.
    public static TerminalKind? Asked(UnitState state, TerminalKind terminal)
    {
        if (state.Kind == UnitKind.DefaultedSequence)
        {
            return Defaulted.Contains(terminal) ? terminal : null;
        }

        // A select's length is cheap, so Any over it reverses nothing and runs nothing.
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
        if (Asked(state, terminal) is { } asked)
        {
            return state.Source!.Cell(asked);
        }

        // A Reverse that no terminal of the source answers would have to copy the source: left to System.Linq.
        return state.Kind == UnitKind.DefaultedSequence && terminal != TerminalKind.Contains
            && UnitRows.Enumerated.TryGetValue(terminal, out var emission)
            ? EmissionWalks.Cell(emission, state.Source!.Walk(TerminalKind.Sum))
            : null;
    }
}
