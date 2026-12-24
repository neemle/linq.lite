namespace LinqLite.Emit;

// Items after or before a bare T[] or List<T>: one is the reference's AppendPrepend1Iterator, more its AppendPrependN.
internal sealed class AppendPrependRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => state.Kind == UnitKind.AppendPrepend1
        ? "AppendPrepend1Iterator"
        : "AppendPrependN";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op is OperatorKind.Append or OperatorKind.Prepend
        ? new UnitEdge(UnitTable.WrapperNOver(state.Source!))
        : null;

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => EmissionWalks.Wrapped(state, terminal);
}
