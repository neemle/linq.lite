using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ExpectedCount
{
    private static int Table => RootTraits.Collections.Sum(root => StatePaths.Rows(root).Sum(Cells));

    public static int From(OracleSet set) =>
        (Table * set.Corpus.Count)
        + set.Families.Sum(selection =>
            selection.Shapes.Sum(shape => set.EntriesOf(selection, shape).Count()));

    public static int Methods(OracleSet set) =>
        (Table * set.Corpus.Count)
        + set.Families.Sum(selection => selection.Shapes.Count * Rows(set, selection));

    private static int Rows(OracleSet set, FamilySelection selection) =>
        ChainGroups.Rowed(selection.Family) ? 1 : set.Corpus.Count(selection.Applies);

    // A Concat link runs once per root kind of its operand, as does every terminal over the state it leads to.
    private static int Cells(UnitState state) =>
        Enum.GetValues<OperatorKind>().Where(op => state.Next(op) is not null)
            .Sum(op => op == OperatorKind.Concat ? RootTraits.Collections.Count : 1)
        + (Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null)
            * (state.Kind == UnitKind.Concat2 ? RootTraits.Collections.Count : 1));
}
