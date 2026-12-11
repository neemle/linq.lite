using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

internal static class WideOracle
{
    private const int Wide = 10_000;

    private static readonly ChainFamily[] Widened =
        [ChainFamily.Length3, ChainFamily.Length4, ChainFamily.Typed, ChainFamily.Cycle];

    public static OracleProgram Program { get; } = OracleProgram.Build(Set());

    private static OracleSet Set()
    {
        var table = ChainWalk.TableShapes();
        var wide = FamilySelections.All(table, Wide);
        var families = FamilySelections.All(table)
            .Select(selection => Widened.Contains(selection.Family)
                ? wide.Single(other => other.Family == selection.Family)
                : selection)
            .ToList();
        return new OracleSet(Corpus.Entries, families);
    }
}
