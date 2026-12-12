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
        (UnitKind.ArrayIEnumerableWhere, OperatorKind.Where) => UnitTable.ArrayIEnumerableWhere,
        (UnitKind.ArrayIEnumerableWhere, OperatorKind.Select) => UnitTable.ArrayIEnumerableWhereSelect,
        (UnitKind.ArrayIEnumerableWhereSelect, OperatorKind.Where) => UnitTable.ArrayIEnumerableWhere,
        (UnitKind.ArrayIEnumerableWhereSelect, OperatorKind.Select) => UnitTable.ArrayIEnumerableWhereSelect,
        (UnitKind.ArraySelect, OperatorKind.Where) => UnitTable.ArrayIEnumerableWhere,
        (UnitKind.ArraySelect, OperatorKind.Select) => UnitTable.ArraySelect,
        (UnitKind.ArrayWhereSelect, OperatorKind.Where) => UnitTable.ArrayIEnumerableWhere,
        (UnitKind.ArrayWhereSelect, OperatorKind.Select) => UnitTable.ArrayWhereSelect,
        (UnitKind.ListRoot, OperatorKind.Where) => UnitTable.ListWhere,
        (UnitKind.ListRoot, OperatorKind.Select) => UnitTable.ListSelect,
        (UnitKind.ListWhere, OperatorKind.Where) => UnitTable.ListWhere,
        (UnitKind.ListWhere, OperatorKind.Select) => UnitTable.ListWhereSelect,
        (UnitKind.ListIEnumerableWhere, OperatorKind.Where) => UnitTable.ListIEnumerableWhere,
        (UnitKind.ListIEnumerableWhere, OperatorKind.Select) => UnitTable.ListIEnumerableWhereSelect,
        (UnitKind.ListIEnumerableWhereSelect, OperatorKind.Where) => UnitTable.ListIEnumerableWhere,
        (UnitKind.ListIEnumerableWhereSelect, OperatorKind.Select) => UnitTable.ListIEnumerableWhereSelect,
        (UnitKind.ListSelect, OperatorKind.Where) => UnitTable.ListIEnumerableWhere,
        (UnitKind.ListSelect, OperatorKind.Select) => UnitTable.ListSelect,
        (UnitKind.ListWhereSelect, OperatorKind.Where) => UnitTable.ListIEnumerableWhere,
        (UnitKind.ListWhereSelect, OperatorKind.Select) => UnitTable.ListWhereSelect,
        _ => null,
    };

    public TerminalEmission? Answer(TerminalKind terminal) => Kind is UnitKind.ArrayRoot or UnitKind.ListRoot ? null : terminal switch
    {
        TerminalKind.Count => TerminalEmission.FusedCount,
        TerminalKind.Sum => TerminalEmission.FusedSum,
        TerminalKind.ToList => TerminalEmission.FusedToList,
        TerminalKind.CountPredicate => TerminalEmission.FusedCountPredicate,
        TerminalKind.AnyPredicate => TerminalEmission.FusedAnyPredicate,
        TerminalKind.AllPredicate => TerminalEmission.FusedAllPredicate,
        _ => null,
    };
}
