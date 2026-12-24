namespace LinqLite.Emit;

// A sequence followed by a second one: the reference's Concat2Iterator. Only an index form follows it yet.
internal sealed class ConcatRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => "Concat2Iterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => OperatorTraits.Indexed(op)
        ? new UnitEdge(UnitTable.OpaqueOver(state))
        : null;

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => EmissionWalks.Wrapped(state, terminal);
}
