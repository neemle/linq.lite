using System;
using System.Collections.Generic;

namespace LinqLite.Emit;

public static class UnitTable
{
    public static UnitState ArrayRoot { get; } = new(UnitKind.ArrayRoot, null);

    public static UnitState ArrayWhere { get; } = new(UnitKind.ArrayWhere, "ArrayWhereIterator");

    public static UnitState ArraySelect { get; } = new(UnitKind.ArraySelect, "ArraySelectIterator");

    public static UnitState ArrayWhereSelect { get; } = new(UnitKind.ArrayWhereSelect, "ArrayWhereSelectIterator");

    public static IReadOnlyList<UnitState> States { get; } = [ArrayRoot, ArrayWhere, ArraySelect, ArrayWhereSelect];

    public static UnitState Start(RootKind root) => root switch
    {
        RootKind.Array => ArrayRoot,
        _ => throw new ArgumentOutOfRangeException(nameof(root)),
    };

    public static UnitState? Fold(RootKind root, IEnumerable<OperatorKind> operators)
    {
        var state = Start(root);
        foreach (var op in operators)
        {
            var next = state.Next(op);
            if (next is null)
            {
                return null;
            }

            state = next;
        }

        return state;
    }
}
