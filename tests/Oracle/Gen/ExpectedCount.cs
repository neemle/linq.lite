using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ExpectedCount
{
    private static int Table => Enum.GetValues<RootKind>().Sum(root => StatePaths.Rows(root).Sum(Cells));

    public static int From(OracleSet set) =>
        (Table * set.Corpus.Count)
        + set.Families.Sum(selection => selection.Shapes.Count * set.Corpus.Count(selection.Applies));

    public static int Methods(OracleSet set) =>
        (Table * set.Corpus.Count)
        + set.Families.Sum(selection => selection.Shapes.Count * Rows(set, selection));

    private static int Rows(OracleSet set, FamilySelection selection) =>
        ChainGroups.Rowed(selection.Family) ? 1 : set.Corpus.Count(selection.Applies);

    // A Concat link runs once per root kind of its operand, as does every terminal over the state it leads to.
    private static int Cells(UnitState state) =>
        Enum.GetValues<OperatorKind>().Where(op => state.Next(op) is not null)
            .Sum(op => op == OperatorKind.Concat ? Enum.GetValues<RootKind>().Length : 1)
        + (Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null)
            * (state.Kind == UnitKind.Concat2 ? Enum.GetValues<RootKind>().Length : 1));
}
