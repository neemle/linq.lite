using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ExpectedCount
{
    public static int FromTable() => UnitTable.States.Sum(Cells) * Corpus.Lengths.Count;

    private static int Cells(UnitState state) =>
        Enum.GetValues<OperatorKind>().Count(op => state.Next(op) is not null)
        + Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null);
}
