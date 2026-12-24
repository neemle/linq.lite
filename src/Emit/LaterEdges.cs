namespace LinqLite.Emit;

// The states a later operator leads to. The unit table's state walk (Next) does not see these edges.
internal static class LaterEdges
{
    public static UnitEdge? Of(UnitState state, OperatorKind op) =>
        state.OverACollection || state.HasWrapper ? null : To(state, op);

    private static UnitEdge Yielded(UnitState state) => new(state.Kind switch
    {
        UnitKind.ArrayRoot => UnitTable.Of(UnitKind.ArrayOpaqueSequence),
        UnitKind.ListRoot => UnitTable.Of(UnitKind.ListOpaqueSequence),
        _ => UnitTable.OpaqueOver(state),
    });

    private static UnitEdge? To(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.SelectMany or OperatorKind.SelectManyIndexed => new UnitEdge(UnitTable.SelectManyOver(state)),
        OperatorKind.Distinct or OperatorKind.DistinctComparer => new UnitEdge(UnitTable.DistinctOver(state)),
        // Its ToList has the capacity of its count, which the answers of an enumerable iterator give.
        OperatorKind.Union => new UnitEdge(UnitTable.EnumerableSelectOver(state)),
        OperatorKind.TakeWhile or OperatorKind.TakeWhileIndexed or OperatorKind.SkipWhile
            or OperatorKind.SkipWhileIndexed or OperatorKind.Index or OperatorKind.Zip or OperatorKind.ZipSelector
            or OperatorKind.Zip3 or OperatorKind.SelectManyResult or OperatorKind.SelectManyResultIndexed
            or OperatorKind.Except or OperatorKind.Intersect or OperatorKind.ExceptBy or OperatorKind.IntersectBy
            or OperatorKind.DistinctBy or OperatorKind.Join or OperatorKind.LeftJoin
            or OperatorKind.GroupJoin or OperatorKind.UnionBy => Yielded(state),
        _ => null,
    };
}
