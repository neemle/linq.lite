using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// The states the Table space takes one row for: the flat states, and the two windows over each bare root.
internal static class TableStates
{
    public static IReadOnlyList<UnitState> All { get; } =
    [
        .. UnitTable.States,
        UnitTable.ArrayRoot.Next(OperatorKind.Skip)!,
        UnitTable.ListRoot.Next(OperatorKind.Skip)!,
        UnitTable.ArraySelect.Next(OperatorKind.Skip)!,
        UnitTable.ListSelect.Next(OperatorKind.Skip)!,
    ];

    public static int Cells => All.Sum(state =>
        Enum.GetValues<OperatorKind>().Count(op => state.Next(op) is not null)
        + Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null));
}
