using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed class FlatRule : IUnitRule
{
    private static readonly Dictionary<UnitKind, UnitRow> Rows = UnitRows.All.ToDictionary(row => row.Kind);

    public string? ReferenceClass(UnitState state) => Rows[state.Kind].ReferenceClass;

    public UnitEdge? Next(UnitState state, OperatorKind op) =>
        Rows[state.Kind].Transitions.TryGetValue(op, out var next) ? new UnitEdge(UnitTable.Of(next))
        : state.ReferenceClass is null ? Structural(state, op)
        : Selected(state.Kind, op);

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        Rows[state.Kind].Answers.TryGetValue(terminal, out var answer) ? answer : null;

    // Over a bare root: Skip and Take build a window (an empty array skipped is empty), Append and Prepend a wrapper.
    private static UnitEdge? Structural(UnitState root, OperatorKind op) => op switch
    {
        OperatorKind.Skip => new UnitEdge(UnitTable.WindowOver(root), root.Kind == UnitKind.ArrayRoot),
        OperatorKind.Take => new UnitEdge(UnitTable.WindowOver(root), true),
        OperatorKind.Append => new UnitEdge(UnitTable.WrapperOver(root, true)),
        OperatorKind.Prepend => new UnitEdge(UnitTable.WrapperOver(root, false)),
        _ => null,
    };

    // Skip and Take after a select build a window with the selector.
    private static UnitEdge? Selected(UnitKind select, OperatorKind op) => (select, op) switch
    {
        (UnitKind.ArraySelect, OperatorKind.Skip or OperatorKind.Take) => Window(UnitTable.ArrayRoot, true, true),
        (UnitKind.ListSelect, OperatorKind.Skip) => Window(UnitTable.ListRoot, false, true),
        (UnitKind.ListSelect, OperatorKind.Take) => Window(UnitTable.ListRoot, true, false),
        _ => null,
    };

    private static UnitEdge Window(UnitState root, bool mayCollapse, bool mayKeepSource) =>
        new(UnitTable.SelectWindowOver(root), mayCollapse, mayKeepSource);
}
