namespace LinqLite.Emit;

// A bare T[] or List<T> followed by others: one is the reference's Concat2Iterator, more are its ConcatNIterator.
internal sealed class ConcatRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => state.Kind == UnitKind.Concat2
        ? "Concat2Iterator"
        : "ConcatNIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op == OperatorKind.Concat
        ? new UnitEdge(UnitTable.ConcatNOver(state.Source!))
        : null;

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => EmissionWalks.Wrapped(state, terminal);
}
