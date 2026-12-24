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
        OperatorKind.TakeWhile or OperatorKind.TakeWhileIndexed
            or OperatorKind.SkipWhile or OperatorKind.SkipWhileIndexed or OperatorKind.Index or OperatorKind.Zip => Yielded(state),
        OperatorKind.SelectMany or OperatorKind.SelectManyIndexed => new UnitEdge(UnitTable.SelectManyOver(state)),
        OperatorKind.Distinct => new UnitEdge(UnitTable.DistinctOver(state)),
        _ => null,
    };
}
