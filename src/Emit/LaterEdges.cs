namespace LinqLite.Emit;

// The states a later operator leads to. The unit table's state walk (Next) does not see these edges.
internal static class LaterEdges
{
    public static UnitEdge? Of(UnitState state, OperatorKind op) =>
        state.OverACollection || state.HasWrapper ? null : To(state, op);

    private static UnitEdge? To(UnitState state, OperatorKind op) => op switch
    {
        _ => null,
    };
}
