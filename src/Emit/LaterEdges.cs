using System.Collections.Generic;

namespace LinqLite.Emit;

// Edges of later operators: an iterator hides a wrapper from terminals; Cast over a collection is another one.
internal static class LaterEdges
{
    private static readonly HashSet<UnitKind> Filtered =
    [
        UnitKind.ArrayWhere, UnitKind.ArraySelect, UnitKind.ArrayWhereSelect, UnitKind.ArrayIEnumerableWhere,
        UnitKind.ArrayIEnumerableWhereSelect, UnitKind.ListWhere, UnitKind.ListSelect, UnitKind.ListWhereSelect,
        UnitKind.ListIEnumerableWhere, UnitKind.ListIEnumerableWhereSelect,
    ];

    public static UnitEdge? Of(UnitState state, OperatorKind op) =>
        state.Kind == UnitKind.Ordered || OperatorTraits.Orders(op) ? OrderRule.Opened(state, op)
        : state.OverACollection || (Adds(state) && op != OperatorKind.Index) || state.IsComposed ? null
        : GroupForm.Is(op) ? new UnitEdge(UnitTable.GroupedOver(state))
        : To(state, op);

    private static bool Adds(UnitState state) => state.IsWrapper || (state.Source is { } source && Adds(source));

    private static UnitEdge Yielded(UnitState state) => new(state.Kind switch
    {
        UnitKind.ArrayRoot => UnitTable.Of(UnitKind.ArrayOpaqueSequence),
        UnitKind.ListRoot => UnitTable.Of(UnitKind.ListOpaqueSequence),
        _ => UnitTable.OpaqueOver(state),
    });

    private static readonly HashSet<OperatorKind> Yielding =
    [
        OperatorKind.TakeWhile, OperatorKind.TakeWhileIndexed, OperatorKind.SkipWhile, OperatorKind.SkipWhileIndexed,
        OperatorKind.Index, OperatorKind.Zip, OperatorKind.Chunk,
        OperatorKind.ZipSelector, OperatorKind.Zip3, OperatorKind.SelectManyResult,
        OperatorKind.SelectManyResultIndexed, OperatorKind.Except, OperatorKind.Intersect, OperatorKind.ExceptBy,
        OperatorKind.IntersectBy, OperatorKind.DistinctBy, OperatorKind.Join, OperatorKind.LeftJoin,
        OperatorKind.GroupJoin, OperatorKind.UnionBy, OperatorKind.RightJoin, OperatorKind.SelectManyIndexed,
    ];

    private static UnitEdge? To(UnitState state, OperatorKind op) => op switch
    {
        _ when Yielding.Contains(op) => Yielded(state),
        OperatorKind.SelectMany => new UnitEdge(UnitTable.SelectManyOver(state)),
        OperatorKind.Distinct or OperatorKind.DistinctComparer => new UnitEdge(UnitTable.DistinctOver(state)),
        OperatorKind.Union => new UnitEdge(UnitTable.EnumerableSelectOver(state)),
        OperatorKind.FannedTake => new UnitEdge(UnitTable.TakenOver(state)),
        _ => Otherwise(state, op),
    };

    // DefaultIfEmpty also stands over a bare root, a window, and what Skip, Take and Where leave of them.
    private static readonly HashSet<UnitKind> Defaultable =
    [
        .. Filtered, UnitKind.ArrayRoot, UnitKind.ListRoot, UnitKind.IListSkipTake, UnitKind.IListSkipTakeSelect,
        UnitKind.IEnumerableSkipTake, UnitKind.IteratorSelect, UnitKind.IEnumerableWhere,
        UnitKind.IEnumerableWhereSelect, UnitKind.IEnumerableSelect,
    ];

    private static UnitEdge? Otherwise(UnitState state, OperatorKind op) =>
        OperatorTraits.Converts(op) ? Converted(state, op)
        : op is OperatorKind.DefaultIfEmpty or OperatorKind.DefaultIfEmptyValue
            ? Defaultable.Contains(state.Kind) ? new UnitEdge(UnitTable.DefaultedOver(state)) : null
        : Filtered.Contains(state.Kind) ? Composed(state, op)
        : op == OperatorKind.Reverse && state.Kind is UnitKind.ArrayRoot or UnitKind.ListRoot ? Composed(state, op)
        : null;

    private static UnitEdge? Converted(UnitState state, OperatorKind op) =>
        op == OperatorKind.OfType ? new UnitEdge(UnitTable.WhereOver(state))
        : state.IsCollection || state.Kind == UnitKind.RangeSelect ? null
        : Yielded(state);

    private static UnitEdge? Composed(UnitState state, OperatorKind op) => op == OperatorKind.Reverse
        ? new UnitEdge(UnitTable.ReversedOver(state))
        : null;
}
