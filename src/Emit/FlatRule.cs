using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed class FlatRule : IUnitRule
{
    private static readonly Dictionary<UnitKind, UnitRow> Rows = UnitRows.All.ToDictionary(row => row.Kind);

    public string? ReferenceClass(UnitState state) => Rows[state.Kind].ReferenceClass;

    public UnitEdge? Next(UnitState state, OperatorKind op) =>
        Rows[state.Kind].Transitions.TryGetValue(op, out var next) ? new UnitEdge(UnitTable.Of(next))
        : state.Kind is UnitKind.ArrayRoot or UnitKind.ListRoot ? Structural(state, op)
        : Partitioned(state.Kind, op);

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        Rows[state.Kind].Answers.TryGetValue(terminal, out var answer) ? answer : null;

    // Over a bare root: Skip and Take build a window (an empty array skipped is empty), the rest here a wrapper.
    private static UnitEdge? Structural(UnitState root, OperatorKind op) => op switch
    {
        OperatorKind.Skip => new UnitEdge(UnitTable.WindowOver(root), root.Kind == UnitKind.ArrayRoot),
        OperatorKind.Take => new UnitEdge(UnitTable.WindowOver(root), true),
        OperatorKind.Append => new UnitEdge(UnitTable.WrapperOver(root, true)),
        OperatorKind.Prepend => new UnitEdge(UnitTable.WrapperOver(root, false)),
        OperatorKind.Concat => new UnitEdge(UnitTable.ConcatOver(root)),
        _ => null,
    };

    private static UnitEdge? Partitioned(UnitKind source, OperatorKind op) => (source, op) switch
    {
        (UnitKind.ArraySelect, OperatorKind.Skip or OperatorKind.Take) => Window(UnitTable.ArrayRoot, true, true),
        (UnitKind.ListSelect, OperatorKind.Skip) => Window(UnitTable.ListRoot, false, true) with
        {
            SplitsAnswers = true,
        },
        (UnitKind.ListSelect, OperatorKind.Take) => Window(UnitTable.ListRoot, true, false),
        (UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence, _) => Sequenced(UnitTable.Of(source), op),
        _ => Wrapping(source) ? SkipTakeRule.Over(UnitTable.Of(source), op) : null,
    };

    private static UnitEdge? Sequenced(UnitState source, OperatorKind op) =>
        op is OperatorKind.Skip or OperatorKind.Take
            ? OpaqueRule.Partitioned(source, op)
            : OpaqueRule.Added(source, op);

    private static bool Wrapping(UnitKind kind) => kind
        is UnitKind.ArrayWhere or UnitKind.ListWhere or UnitKind.ArrayWhereSelect or UnitKind.ListWhereSelect
        or UnitKind.ArrayIEnumerableWhere or UnitKind.ListIEnumerableWhere
        or UnitKind.ArrayIEnumerableWhereSelect or UnitKind.ListIEnumerableWhereSelect
        or UnitKind.ArrayIEnumerableSelect or UnitKind.ListIEnumerableSelect;

    private static UnitEdge Window(UnitState root, bool mayCollapse, bool mayKeepSource) =>
        new(UnitTable.SelectWindowOver(root), mayCollapse, mayKeepSource);
}
