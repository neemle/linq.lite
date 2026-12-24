namespace LinqLite.Emit;

// A compiler iterator over a structural state, after an index overload or a range from the end, and its Select.
internal sealed class OpaqueRule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => Selects(state) ? "IEnumerableSelectIterator" : null;

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.Select => new UnitEdge(Selects(state) ? state : UnitTable.EnumerableSelectOver(state)),
        OperatorKind.WhereIndexed or OperatorKind.SelectIndexed => new UnitEdge(UnitTable.OpaqueOver(state)),
        OperatorKind.Skip or OperatorKind.Take => Partitioned(state, op),
        _ => Selects(state) ? null : Added(state, op),
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        (Selects(state) ? UnitRows.Enumerated : UnitRows.Sequenced).TryGetValue(terminal, out var emission)
            ? EmissionWalks.Cell(emission, Walk(state))
            : null;

    public static UnitEdge? Added(UnitState source, OperatorKind op) => op switch
    {
        OperatorKind.Append => new UnitEdge(UnitTable.WrapperOver(source, true)),
        OperatorKind.Prepend => new UnitEdge(UnitTable.WrapperOver(source, false)),
        OperatorKind.Concat => new UnitEdge(UnitTable.ConcatOver(source)),
        _ => null,
    };

    public static WalkForm Walk(UnitState state) => state.Kind switch
    {
        UnitKind.ArrayRoot => WalkForm.Array,
        UnitKind.ListRoot => WalkForm.Enumerator,
        UnitKind.AppendPrepend1 or UnitKind.AppendPrependN or UnitKind.Concat2 or UnitKind.ConcatN
            or UnitKind.OpaqueSequence or UnitKind.IEnumerableSelect => Walk(state.Source!),
        _ => state.Walk(TerminalKind.Sum),
    };

    private static bool Selects(UnitState state) => state.Kind == UnitKind.IEnumerableSelect;

    public static UnitEdge? Partitioned(UnitState state, OperatorKind op) =>
        Selects(state) ? SkipTakeRule.Over(state, op)
        : op == OperatorKind.Skip ? new UnitEdge(UnitTable.SkipTakeOver(state, false))
        : new UnitEdge(UnitTable.SkipTakeOver(state, true), true);
}
