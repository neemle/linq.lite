namespace LinqLite.Emit;

// Enumerable.Repeat: the reference's RepeatIterator, an IList<T> with no Select of its own.
internal sealed class RepeatRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => "RepeatIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Select => new UnitEdge(UnitTable.IteratorSelectOver(state)),
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.Skip or OperatorKind.Take => new UnitEdge(state, true),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => terminal switch
    {
        TerminalKind.Contains => RootAnswers.Cell(TerminalEmission.RepeatContains, WalkForm.Index),
        TerminalKind.ToArray => RootAnswers.Cell(TerminalEmission.RepeatToArray, WalkForm.Index),
        TerminalKind.ToList => RootAnswers.Cell(TerminalEmission.RepeatToList, WalkForm.Index),
        _ => RootAnswers.Bare(terminal),
    };
}
