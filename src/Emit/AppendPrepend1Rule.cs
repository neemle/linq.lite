namespace LinqLite.Emit;

// One item after or before a bare T[] or List<T>: the reference's AppendPrepend1Iterator. No link leaves it yet.
internal sealed class AppendPrepend1Rule : IUnitRule
{
    public string? ReferenceClass(UnitState state) => "AppendPrepend1Iterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => null;

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) => terminal switch
    {
        TerminalKind.Count => EmissionWalks.Cell(
            TerminalEmission.WrappedCount,
            state.Source!.Kind == UnitKind.ArrayRoot ? WalkForm.Array : WalkForm.CountOnly),
        TerminalKind.Sum => EmissionWalks.Cell(TerminalEmission.WrappedSum, Walk(state)),
        TerminalKind.ToList => EmissionWalks.Cell(TerminalEmission.WrappedToList, Walk(state)),
        _ => null,
    };

    private static WalkForm Walk(UnitState state) =>
        state.Source!.Kind == UnitKind.ArrayRoot ? WalkForm.Array : WalkForm.Span;
}
