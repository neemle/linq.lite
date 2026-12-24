using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ExpectedCount
{
    private static int Table => Enum.GetValues<RootKind>().Sum(root =>
    {
        var paths = StatePaths.From(UnitTable.Start(root));
        return StatePaths.Rows(root).Sum(state => Cells(state, paths[state]));
    });

    public static int From(OracleSet set) =>
        (Table * set.Corpus.Count)
        + set.Families.Sum(selection => selection.Shapes.Count * set.Corpus.Count(selection.Applies));

    public static int Methods(OracleSet set) =>
        (Table * set.Corpus.Count)
        + set.Families.Sum(selection => selection.Shapes.Count * Rows(set, selection));

    private static int Rows(OracleSet set, FamilySelection selection) =>
        ChainGroups.Rowed(selection.Family) ? 1 : set.Corpus.Count(selection.Applies);

    // A chain with a Concat link runs once per root kind of its first operand.
    private static int Cells(UnitState state, IReadOnlyList<OperatorKind> path)
    {
        var kinds = Enum.GetValues<RootKind>().Length;
        var chains = path.Contains(OperatorKind.Concat) ? kinds : 1;
        return Enum.GetValues<OperatorKind>().Where(op => state.Next(op) is not null)
                .Sum(op => op == OperatorKind.Concat ? kinds : chains)
            + (Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null) * chains);
    }
}
