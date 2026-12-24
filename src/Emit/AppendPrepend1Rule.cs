namespace LinqLite.Emit;

// One item after or before a bare T[] or List<T>: the reference's AppendPrepend1Iterator. No link leaves it yet.
internal sealed class AppendPrepend1Rule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => "AppendPrepend1Iterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => null;

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => EmissionWalks.Wrapped(state, terminal);
}
