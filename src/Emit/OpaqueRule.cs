namespace LinqLite.Emit;

// A compiler iterator over another state, and the enumerable select over it: every answer enumerates.
internal sealed class OpaqueRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) =>
        state.Kind == UnitKind.IEnumerableSelect ? "IEnumerableSelectIterator" : null;

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.Select => new UnitEdge(
            state.Kind == UnitKind.IEnumerableSelect ? state : UnitTable.SelectOver(state)),
        _ when state.Kind == UnitKind.IEnumerableSelect => SkipTakeRule.Over(state, op),
        OperatorKind.WhereIndexed or OperatorKind.SelectIndexed => new UnitEdge(state),
        OperatorKind.Skip => new UnitEdge(UnitTable.SkipTakeOver(state, false)),
        OperatorKind.Take => new UnitEdge(UnitTable.SkipTakeOver(state, true), true),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal)
    {
        var answers = state.Kind == UnitKind.IEnumerableSelect ? UnitRows.Enumerated : UnitRows.Sequenced;
        return answers.TryGetValue(terminal, out var emission)
            ? EmissionWalks.Cell(emission, state.Source!.Walk(TerminalKind.Sum))
            : null;
    }
}
