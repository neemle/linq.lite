namespace LinqLite.Emit;

internal interface IUnitRule
{
    string? ReferenceClass(UnitState state);

    UnitEdge? Next(UnitState state, OperatorKind op);

    UnitAnswer? Answer(UnitState state, TerminalKind terminal);
}
