using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed class FlatRule : IUnitRule
{
    private static readonly Dictionary<UnitKind, UnitRow> Rows = UnitRows.All.ToDictionary(row => row.Kind);

    public string? ReferenceClass(UnitState state) => Rows[state.Kind].ReferenceClass;

    public UnitEdge? Next(UnitState state, OperatorKind op) =>
        Rows[state.Kind].Transitions.TryGetValue(op, out var next) ? new UnitEdge(UnitTable.Of(next))
        : state.ReferenceClass is null ? Partitioned(state, op)
        : Selected(state.Kind, op);

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        Rows[state.Kind].Answers.TryGetValue(terminal, out var answer) ? answer : null;

    // Skip and Take build a window: over a bare root (an empty array skipped is empty) or with a select's selector.
    private static UnitEdge? Partitioned(UnitState root, OperatorKind op) => op switch
    {
        OperatorKind.Skip => new UnitEdge(UnitTable.WindowOver(root), root.Kind == UnitKind.ArrayRoot),
        OperatorKind.Take => new UnitEdge(UnitTable.WindowOver(root), true),
        _ => null,
    };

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
