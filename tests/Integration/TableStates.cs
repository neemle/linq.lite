using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// The states the Table space takes one row for: the flat states, the two windows over each bare root, one state for
// each rule row of the where states over them, and the appending and the prepending wrapper over each root.
internal static class TableStates
{
    public static IReadOnlyList<UnitState> All { get; } =
    [
        .. UnitTable.States,
        UnitTable.ArrayRoot.Next(OperatorKind.Skip)!,
        UnitTable.ListRoot.Next(OperatorKind.Skip)!,
        UnitTable.ArraySelect.Next(OperatorKind.Skip)!,
        UnitTable.ListSelect.Next(OperatorKind.Skip)!,
        .. Filtered(UnitTable.ArrayRoot.Next(OperatorKind.Skip)!),
        .. Filtered(UnitTable.ListRoot.Next(OperatorKind.Skip)!),
        .. Filtered(UnitTable.ArraySelect.Next(OperatorKind.Skip)!),
        .. Filtered(UnitTable.ListSelect.Next(OperatorKind.Skip)!),
        .. Nested(UnitTable.ArrayRoot.Next(OperatorKind.Skip)!),
        .. Nested(UnitTable.ListRoot.Next(OperatorKind.Skip)!),
        .. Wrappers(UnitTable.ArrayRoot),
        .. Wrappers(UnitTable.ListRoot),
    ];

    public static int Cells => All.Sum(state =>
        Enum.GetValues<OperatorKind>().Count(op => state.Next(op) is not null)
        + Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null));

    private static UnitState[] Wrappers(UnitState root) =>
        [root.Next(OperatorKind.Append)!, root.Next(OperatorKind.Prepend)!];

    // The where and the where-select over one window.
    private static UnitState[] Filtered(UnitState window)
    {
        var where = window.Next(OperatorKind.Where)!;
        return [where, where.Next(OperatorKind.Select)!];
    }

    // The where and the where-select over a where-select over a window: one row each per root, whatever the window.
    private static UnitState[] Nested(UnitState window) => Filtered(Filtered(window)[1]);
}
