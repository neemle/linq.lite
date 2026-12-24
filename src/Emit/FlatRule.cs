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
        : null;

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        Rows[state.Kind].Answers.TryGetValue(terminal, out var answer) ? answer : null;

    // Skip and Take over a bare root build the window; over an empty array Skip gives the empty array instead.
    private static UnitEdge? Partitioned(UnitState root, OperatorKind op) => op switch
    {
        OperatorKind.Skip => new UnitEdge(UnitTable.WindowOver(root), root.Kind == UnitKind.ArrayRoot),
        OperatorKind.Take => new UnitEdge(UnitTable.WindowOver(root), true),
        _ => null,
    };
}
