namespace LinqLite.Emit;

public sealed class UnitState
{
    internal UnitState(UnitKind kind, string? referenceClass)
    {
        Kind = kind;
        ReferenceClass = referenceClass;
    }

    public UnitKind Kind { get; }

    public string Name => Kind.ToString();

    public string? ReferenceClass { get; }

    public UnitState? Next(OperatorKind op) => (Kind, op) switch
    {
        (UnitKind.ArrayRoot, OperatorKind.Where) => UnitTable.ArrayWhere,
        (UnitKind.ArrayRoot, OperatorKind.Select) => UnitTable.ArraySelect,
        (UnitKind.ArrayWhere, OperatorKind.Where) => UnitTable.ArrayWhere,
        (UnitKind.ArrayWhere, OperatorKind.Select) => UnitTable.ArrayWhereSelect,
        (UnitKind.ArraySelect, OperatorKind.Select) => UnitTable.ArraySelect,
        (UnitKind.ArrayWhereSelect, OperatorKind.Select) => UnitTable.ArrayWhereSelect,
        _ => null,
    };

    public TerminalEmission? Answer(TerminalKind terminal) => Kind == UnitKind.ArrayRoot ? null : terminal switch
    {
        TerminalKind.Count => TerminalEmission.FusedCount,
        TerminalKind.Sum => TerminalEmission.FusedSum,
        TerminalKind.ToList => TerminalEmission.FusedToList,
        _ => null,
    };
}
