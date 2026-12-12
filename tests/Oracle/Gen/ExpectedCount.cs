using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ExpectedCount
{
    public static int From(OracleSet set) =>
        (UnitTable.States.Sum(Cells) * set.Corpus.Count)
        + set.Families.Sum(selection => selection.Shapes.Count * set.Corpus.Count(selection.Applies));

    public static int Methods(OracleSet set) =>
        (UnitTable.States.Sum(Cells) * set.Corpus.Count)
        + set.Families.Sum(selection => selection.Shapes.Count * Rows(set, selection));

    private static int Rows(OracleSet set, FamilySelection selection) =>
        ChainGroups.Rowed(selection.Family) ? 1 : set.Corpus.Count(selection.Applies);

    private static int Cells(UnitState state) =>
        Enum.GetValues<OperatorKind>().Count(op => state.Next(op) is not null)
        + Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null);
}
