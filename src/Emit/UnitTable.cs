using System;
using System.Collections.Generic;

namespace LinqLite.Emit;

public static class UnitTable
{
    public static UnitState ArrayRoot { get; } = new(UnitKind.ArrayRoot, null);

    public static UnitState ArrayWhere { get; } = new(UnitKind.ArrayWhere, "ArrayWhereIterator");

    public static UnitState ArraySelect { get; } = new(UnitKind.ArraySelect, "ArraySelectIterator");

    public static UnitState ArrayWhereSelect { get; } = new(UnitKind.ArrayWhereSelect, "ArrayWhereSelectIterator");

    public static UnitState ArrayIEnumerableWhere { get; } =
        new(UnitKind.ArrayIEnumerableWhere, "IEnumerableWhereIterator");

    public static UnitState ArrayIEnumerableWhereSelect { get; } =
        new(UnitKind.ArrayIEnumerableWhereSelect, "IEnumerableWhereSelectIterator");

    public static UnitState ListRoot { get; } = new(UnitKind.ListRoot, null);

    public static UnitState ListWhere { get; } = new(UnitKind.ListWhere, "ListWhereIterator");

    public static UnitState ListSelect { get; } = new(UnitKind.ListSelect, "ListSelectIterator");

    public static UnitState ListWhereSelect { get; } = new(UnitKind.ListWhereSelect, "ListWhereSelectIterator");

    public static UnitState ListIEnumerableWhere { get; } =
        new(UnitKind.ListIEnumerableWhere, "IEnumerableWhereIterator");

    public static UnitState ListIEnumerableWhereSelect { get; } =
        new(UnitKind.ListIEnumerableWhereSelect, "IEnumerableWhereSelectIterator");

    public static IReadOnlyList<UnitState> States { get; } =
    [
        ArrayRoot,
        ArrayWhere,
        ArraySelect,
        ArrayWhereSelect,
        ArrayIEnumerableWhere,
        ArrayIEnumerableWhereSelect,
        ListRoot,
        ListWhere,
        ListSelect,
        ListWhereSelect,
        ListIEnumerableWhere,
        ListIEnumerableWhereSelect,
    ];

    public static UnitState Start(RootKind root) => root switch
    {
        RootKind.Array => ArrayRoot,
        RootKind.List => ListRoot,
        _ => throw new ArgumentOutOfRangeException(nameof(root)),
    };

    public static FoldResult Fold(RootKind root, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        var state = Start(root);
        var index = 0;
        foreach (var op in operators)
        {
            var next = state.Next(op);
            if (next is null)
            {
                return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index);
            }

            state = next;
            index++;
        }

        return state.Answer(terminal) is null
            ? FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index)
            : FoldResult.Accept(state);
    }
}
