namespace LinqLite.Emit;

// No window, skip-take or wrapper class overrides Where: the enumerable where iterators, which answer by enumeration.
internal sealed class EnumerableWhereRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => state.Kind == UnitKind.IEnumerableWhere
        ? "IEnumerableWhereIterator"
        : "IEnumerableWhereSelectIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => (state.Kind, op) switch
    {
        (UnitKind.IEnumerableWhere, OperatorKind.Where) => new UnitEdge(state),
        (UnitKind.IEnumerableWhere, OperatorKind.Select) => new UnitEdge(UnitTable.WhereSelectOver(state.Source!)),
        (_, OperatorKind.Select) => new UnitEdge(state),
        (_, OperatorKind.Where) => new UnitEdge(UnitTable.WhereOver(state)),
        (_, OperatorKind.WhereIndexed or OperatorKind.SelectIndexed) => new UnitEdge(UnitTable.OpaqueOver(state)),
        _ => state.HasWrapper ? null : SkipTakeRule.Over(state, op),
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        state.HasWrapper ? EmissionWalks.Past(state, terminal)
        : UnitRows.Enumerated.TryGetValue(terminal, out var emission)
            ? EmissionWalks.Cell(emission, state.Source!.Walk(TerminalKind.Sum))
        : null;
}
