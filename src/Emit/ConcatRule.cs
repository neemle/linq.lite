namespace LinqLite.Emit;

// A source followed by any sequence: one is the reference's Concat2Iterator, more are its ConcatNIterator.
internal sealed class ConcatRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => state.Kind == UnitKind.Concat2
        ? "Concat2Iterator"
        : "ConcatNIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.WhereIndexed or OperatorKind.SelectIndexed => new UnitEdge(UnitTable.OpaqueOver(state)),
        _ when state.IsOpen => null,
        OperatorKind.Concat => new UnitEdge(UnitTable.ConcatNOver(state.Source!)),
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.Select => new UnitEdge(UnitTable.IteratorSelectOver(state)),
        _ => SkipTakeRule.Over(state, op),
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => EmissionWalks.Wrapped(state, terminal);
}
