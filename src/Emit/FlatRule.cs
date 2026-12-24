using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed class FlatRule : IUnitRule
{
    private static readonly Dictionary<UnitKind, UnitRow> Rows =
        UnitRows.All.Concat(CollectionRows.All).ToDictionary(row => row.Kind);

    private static readonly HashSet<UnitKind> Filtered =
    [
        UnitKind.ArrayWhere,
        UnitKind.ListWhere,
        UnitKind.ArrayWhereSelect,
        UnitKind.ListWhereSelect,
        UnitKind.ArrayIEnumerableWhere,
        UnitKind.ListIEnumerableWhere,
        UnitKind.ArrayIEnumerableWhereSelect,
        UnitKind.ListIEnumerableWhereSelect,
        UnitKind.CollectionSelect,
        UnitKind.ArrayOpaqueSequence,
        UnitKind.ListOpaqueSequence,
    ];

    public string? ReferenceClass(UnitState state) => Rows[state.Kind].ReferenceClass;

    public UnitEdge? Next(UnitState state, OperatorKind op) =>
        Rows[state.Kind].Transitions.TryGetValue(op, out var next) ? new UnitEdge(UnitTable.Of(next))
        : state.Kind switch
        {
            UnitKind.ArrayRoot or UnitKind.ListRoot => Structural(state, op),
            UnitKind.CollectionRoot => Wrapper(state, op) ?? Counted(state, op),
            UnitKind.IndexedRoot => Wrapper(state, op) ?? Windowed(state, op),
            _ => Partitioned(state, op),
        };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal) =>
        Rows[state.Kind].Answers.TryGetValue(terminal, out var answer) ? answer : null;

    // Over a bare root: Skip and Take build a window (an empty array skipped is empty), the rest here a wrapper.
    private static UnitEdge? Structural(UnitState root, OperatorKind op) => Wrapper(root, op) ?? Windowed(root, op);

    private static UnitEdge? Wrapper(UnitState root, OperatorKind op) => op switch
    {
        OperatorKind.Append => new UnitEdge(UnitTable.WrapperOver(root, true)),
        OperatorKind.Prepend => new UnitEdge(UnitTable.WrapperOver(root, false)),
        OperatorKind.Concat => new UnitEdge(UnitTable.ConcatOver(root)),
        _ => null,
    };

    private static UnitEdge? Windowed(UnitState root, OperatorKind op) => op switch
    {
        OperatorKind.Skip => new UnitEdge(UnitTable.WindowOver(root), root.Kind == UnitKind.ArrayRoot),
        OperatorKind.Take => new UnitEdge(UnitTable.WindowOver(root), true),
        _ => null,
    };

    private static UnitEdge? Counted(UnitState root, OperatorKind op) => op switch
    {
        OperatorKind.Skip => new UnitEdge(UnitTable.SkipTakeOver(root, false)),
        OperatorKind.Take => new UnitEdge(UnitTable.SkipTakeOver(root, true), true),
        _ => null,
    };

    private static UnitEdge? Partitioned(UnitState source, OperatorKind op) => (source.Kind, op) switch
    {
        (UnitKind.ArraySelect, OperatorKind.Skip or OperatorKind.Take) => Window(UnitTable.ArrayRoot, true, true),
        (UnitKind.ListSelect or UnitKind.IndexedSelect, OperatorKind.Skip) =>
            Window(Root(source.Kind), false, true) with { SplitsAnswers = true },
        (UnitKind.ListSelect or UnitKind.IndexedSelect, OperatorKind.Take) => Window(Root(source.Kind), true, false),
        _ => Filtered.Contains(source.Kind) ? SkipTakeRule.Over(source, op) : null,
    };

    private static UnitState Root(UnitKind select) =>
        UnitTable.Of(select == UnitKind.ListSelect ? UnitKind.ListRoot : UnitKind.IndexedRoot);

    private static UnitEdge Window(UnitState root, bool mayCollapse, bool mayKeepSource) =>
        new(UnitTable.SelectWindowOver(root), mayCollapse, mayKeepSource);
}
