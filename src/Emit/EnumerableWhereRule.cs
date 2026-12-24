namespace LinqLite.Emit;

// Neither window class overrides Where: the reference's enumerable where iterators, which answer by enumeration.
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
        _ => null,
    };

    // The walk is the walk of the window below: a list window reads Count at every step and checks no version.
    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        UnitRows.Enumerated.TryGetValue(terminal, out var emission)
            ? EmissionWalks.Cell(
                emission,
                state.Window!.Source!.Kind == UnitKind.ArrayRoot ? WalkForm.Array : WalkForm.LiveIndex)
            : null;
}
