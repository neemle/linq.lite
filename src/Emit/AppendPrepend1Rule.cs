namespace LinqLite.Emit;

// One item after or before a sequence: the reference's AppendPrepend1Iterator. Only an index form follows it yet.
internal sealed class AppendPrepend1Rule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => "AppendPrepend1Iterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => OperatorTraits.Indexed(op)
        ? new UnitEdge(UnitTable.OpaqueOver(state))
        : null;

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => EmissionWalks.Wrapped(state, terminal);
}
