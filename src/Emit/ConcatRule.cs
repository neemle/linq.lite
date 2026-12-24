namespace LinqLite.Emit;

// A source followed by a T[] or List<T>: one is the reference's Concat2Iterator, more are its ConcatNIterator.
internal sealed class ConcatRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => state.Kind == UnitKind.Concat2
        ? "Concat2Iterator"
        : "ConcatNIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Concat => new UnitEdge(UnitTable.ConcatNOver(state.Source!)),
        OperatorKind.Append => new UnitEdge(UnitTable.WrapperOver(state, true)),
        OperatorKind.Prepend => new UnitEdge(UnitTable.WrapperOver(state, false)),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => EmissionWalks.Wrapped(state, terminal);
}
