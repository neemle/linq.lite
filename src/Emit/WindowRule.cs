using System.Collections.Generic;

namespace LinqLite.Emit;

// The window over a bare T[] or List<T>: the reference's IListSkipTakeIterator, which is also an IList<T>.
internal sealed class WindowRule : IUnitRule
{
    private static readonly Dictionary<TerminalKind, UnitAnswer> OverList = new()
    {
        { TerminalKind.Count, Cell(TerminalEmission.WindowCount, WalkForm.CountOnly) },
        { TerminalKind.Sum, Looped(TerminalEmission.FusedSum) },
        { TerminalKind.ToList, Cell(TerminalEmission.WindowToList, WalkForm.Span) },
        { TerminalKind.CountPredicate, Looped(TerminalEmission.FusedCountPredicate) },
        { TerminalKind.AnyPredicate, Looped(TerminalEmission.FusedAnyPredicate) },
        { TerminalKind.AllPredicate, Looped(TerminalEmission.FusedAllPredicate) },
        { TerminalKind.Any, Cell(TerminalEmission.AnyCheapLength, WalkForm.CountOnly) },
        { TerminalKind.First, Cell(TerminalEmission.FirstFound, WalkForm.Index) },
        { TerminalKind.FirstOrDefault, Cell(TerminalEmission.FirstOrDefaultFound, WalkForm.Index) },
        { TerminalKind.Last, Cell(TerminalEmission.LastAtEnd, WalkForm.Index) },
        { TerminalKind.LastOrDefault, Cell(TerminalEmission.LastOrDefaultAtEnd, WalkForm.Index) },
        { TerminalKind.FirstPredicate, Looped(TerminalEmission.FirstMatch) },
        { TerminalKind.FirstOrDefaultPredicate, Looped(TerminalEmission.FirstOrDefaultMatch) },
        { TerminalKind.LastPredicate, Cell(TerminalEmission.WindowLastMatch, WalkForm.Index) },
        { TerminalKind.LastOrDefaultPredicate, Cell(TerminalEmission.WindowLastOrDefaultMatch, WalkForm.Index) },
        { TerminalKind.Single, Cell(TerminalEmission.WindowSingle, WalkForm.Index) },
        { TerminalKind.SingleOrDefault, Cell(TerminalEmission.WindowSingleOrDefault, WalkForm.Index) },
        { TerminalKind.SinglePredicate, Looped(TerminalEmission.SingleMatch) },
        { TerminalKind.SingleOrDefaultPredicate, Looped(TerminalEmission.SingleOrDefaultMatch) },
        { TerminalKind.ElementAt, Cell(TerminalEmission.ElementAtIndexed, WalkForm.Index) },
        { TerminalKind.ElementAtOrDefault, Cell(TerminalEmission.ElementAtOrDefaultIndexed, WalkForm.Index) },
        { TerminalKind.Contains, Cell(TerminalEmission.WindowContains, WalkForm.Span) },
        { TerminalKind.ToArray, Cell(TerminalEmission.WindowToArray, WalkForm.Span) },
        { TerminalKind.Min, Looped(TerminalEmission.FusedMin) },
        { TerminalKind.Max, Looped(TerminalEmission.FusedMax) },
        { TerminalKind.Aggregate, Looped(TerminalEmission.FusedAggregate) },
        { TerminalKind.AggregateSeed, Looped(TerminalEmission.FusedAggregateSeed) },
        { TerminalKind.AggregateSelector, Looped(TerminalEmission.FusedAggregateSelector) },
        { TerminalKind.ToHashSet, Looped(TerminalEmission.FusedToHashSet) },
        { TerminalKind.ToDictionary, Looped(TerminalEmission.FusedToDictionary) },
        { TerminalKind.ToDictionaryElements, Looped(TerminalEmission.FusedToDictionary) },
        { TerminalKind.SequenceEqual, Looped(TerminalEmission.FusedSequenceEqual) },
    };

    public string? ReferenceClass(UnitState state) => "IListSkipTakeIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Skip or OperatorKind.Take => new UnitEdge(state, true),
        OperatorKind.Select => new UnitEdge(UnitTable.SelectWindowOver(state.Source!)),
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.WhereIndexed or OperatorKind.SelectIndexed => new UnitEdge(UnitTable.OpaqueOver(state)),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        !OverList.TryGetValue(terminal, out var cell) ? null
        : state.Source!.Kind == UnitKind.ArrayRoot ? EmissionWalks.Cell(cell.Emission, WalkForm.Array)
        : cell;

    private static UnitAnswer Looped(TerminalEmission emission) => Cell(emission, WalkForm.LiveIndex);

    private static UnitAnswer Cell(TerminalEmission emission, WalkForm walk) => EmissionWalks.Cell(emission, walk);
}
