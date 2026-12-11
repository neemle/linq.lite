using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ExpectedCount
{
    public static int From(OracleSet set) => (UnitTable.States.Sum(Cells) + set.Families.Sum(selection => selection.Shapes.Count)) * set.Corpus.Count;

    private static int Cells(UnitState state) =>
        Enum.GetValues<OperatorKind>().Count(op => state.Next(op) is not null)
        + Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null);
}
