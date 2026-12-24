namespace LinqLite.Emit;

// Enumerable.Range and the selects over it: the reference's RangeIterator, an IList<int>, and RangeSelectIterator.
internal sealed class RangeRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) =>
        state.Kind == UnitKind.RangeRoot ? "RangeIterator" : "RangeSelectIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Select => new UnitEdge(UnitTable.RangeSelect),
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.Skip or OperatorKind.Take => new UnitEdge(state, true),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => (state.Kind, terminal) switch
    {
        (UnitKind.RangeSelect, _) => RootAnswers.Mapped(terminal),
        (_, TerminalKind.Contains) => RootAnswers.Cell(TerminalEmission.RangeContains, WalkForm.CountOnly),
        (_, TerminalKind.ToArray) => RootAnswers.Cell(TerminalEmission.RangeToArray, WalkForm.Index),
        (_, TerminalKind.ToList) => RootAnswers.Cell(TerminalEmission.RangeToList, WalkForm.Index),
        _ => RootAnswers.Bare(terminal),
    };
}
