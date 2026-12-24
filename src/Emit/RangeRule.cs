using System.Collections.Generic;

namespace LinqLite.Emit;

// Enumerable.Range and the selects over it: the reference's RangeIterator, an IList<int>, and RangeSelectIterator.
internal sealed class RangeRule : IUnitRule
{
    private static readonly Dictionary<TerminalKind, UnitAnswer> Bare = new()
    {
        { TerminalKind.Count, Cell(TerminalEmission.RootCount, WalkForm.CountOnly) },
        { TerminalKind.Sum, Looped(TerminalEmission.FusedSum) },
    };

    private static readonly Dictionary<TerminalKind, UnitAnswer> Mapped = new()
    {
        { TerminalKind.Count, Looped(TerminalEmission.MappedCount) },
        { TerminalKind.Sum, Looped(TerminalEmission.FusedSum) },
        { TerminalKind.ToList, Cell(TerminalEmission.FusedToList, WalkForm.Index) },
    };

    public string? ReferenceClass(UnitState state) =>
        state.Kind == UnitKind.RangeRoot ? "RangeIterator" : "RangeSelectIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Select => new UnitEdge(UnitTable.RangeSelect),
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        (state.Kind == UnitKind.RangeRoot ? Bare : Mapped).TryGetValue(terminal, out var cell) ? cell : null;

    private static UnitAnswer Looped(TerminalEmission emission) => Cell(emission, WalkForm.Enumerator);

    private static UnitAnswer Cell(TerminalEmission emission, WalkForm walk) => EmissionWalks.Cell(emission, walk);
}
