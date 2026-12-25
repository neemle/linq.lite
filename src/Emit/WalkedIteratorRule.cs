using System.Collections.Generic;

namespace LinqLite.Emit;

// An iterator of System.Linq and the Select over it: the terminals its overrides answer otherwise stay System.Linq's.
internal sealed class WalkedIteratorRule : IUnitRule
{
    private static readonly HashSet<TerminalKind> Indexed =
        [TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault];

    private static readonly HashSet<TerminalKind> Asked =
        [TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault, TerminalKind.Last, TerminalKind.LastOrDefault];

    private static readonly HashSet<TerminalKind> Sized =
        [TerminalKind.Count, TerminalKind.ToArray, TerminalKind.ToList, TerminalKind.Contains];

    private static readonly Dictionary<UnitKind, HashSet<TerminalKind>> Left = new()
    {
        { UnitKind.DistinctSequence, Indexed },
        { UnitKind.DistinctSelect, Asked },
        { UnitKind.SelectManySequence, Sized },
        { UnitKind.SelectManySelect, Asked },
        { UnitKind.GroupedSequence, [] },
        { UnitKind.TakenSequence, Indexed },
    };

    public string? ReferenceClass(UnitState state) => state.Kind switch
    {
        UnitKind.DistinctSequence => "DistinctIterator",
        UnitKind.SelectManySequence => "SelectManySingleSelectorIterator",
        UnitKind.GroupedSequence => "GroupByIterator",
        UnitKind.TakenSequence => "IEnumerableSkipTakeIterator",
        _ => "IteratorSelectIterator",
    };

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.Select => new UnitEdge(UnitTable.SelectedOver(state)),
        OperatorKind.WhereIndexed or OperatorKind.SelectIndexed => new UnitEdge(UnitTable.OpaqueOver(state)),
        _ => state.Kind == UnitKind.DistinctSequence ? SkipTakeRule.Over(state, op) : null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        !Left[state.Kind].Contains(terminal) && !AsksInnerSequences(state, terminal)
            && UnitRows.Enumerated.TryGetValue(terminal, out var emission)
            ? EmissionWalks.Cell(emission, OpaqueRule.Walk(state.Source!))
            : null;

    private static bool AsksInnerSequences(UnitState state, TerminalKind terminal) =>
        terminal == TerminalKind.Contains && state.Kind == UnitKind.DistinctSequence
        && (state.Source!.Kind == UnitKind.SelectManySequence || AsksInnerSequences(state.Source, terminal));
}
