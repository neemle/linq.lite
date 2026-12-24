namespace LinqLite.Emit;

// A bare T[] or List<T> followed by a second one: the reference's Concat2Iterator. No link leaves it yet.
internal sealed class ConcatRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => "Concat2Iterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => null;

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => EmissionWalks.Wrapped(state, terminal);
}
