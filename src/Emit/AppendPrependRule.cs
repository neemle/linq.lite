namespace LinqLite.Emit;

// Items after or before a source: one is the reference's AppendPrepend1Iterator, more its AppendPrependN.
internal sealed class AppendPrependRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => state.Kind == UnitKind.AppendPrepend1
        ? "AppendPrepend1Iterator"
        : "AppendPrependN";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.WhereIndexed or OperatorKind.SelectIndexed => new UnitEdge(UnitTable.OpaqueOver(state)),
        _ when state.IsOpen => null,
        OperatorKind.Append or OperatorKind.Prepend => new UnitEdge(UnitTable.WrapperNOver(state.Source!)),
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.Select => new UnitEdge(UnitTable.IteratorSelectOver(state)),
        _ => SkipTakeRule.Over(state, op),
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => EmissionWalks.Wrapped(state, terminal);
}
