using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record OracleSet(IReadOnlyList<CorpusEntry> Corpus, IReadOnlyList<FamilySelection> Families)
{
    public const string WholeVariable = "LINQLITE_ORACLE_FULL";

    // Set to 1 for the run before a release: every family takes all of its shapes, none is left to a covering rule.
    public static bool Whole => Environment.GetEnvironmentVariable(WholeVariable) == "1";

    public static OracleSet Default { get; } = Of([]);

    public static OracleSet Of(IEnumerable<string> droppedEntries) =>
        Of(ChainWalk.TableShapes(), droppedEntries);

    public static OracleSet Of(IReadOnlyList<Shape> table, IEnumerable<string> droppedEntries)
    {
        var kept = LinqLite.Oracle.Corpus.Entries.Where(entry => !droppedEntries.Contains(entry.Name));
        return new OracleSet([.. kept], FamilySelections.All(table));
    }

    public IEnumerable<CorpusEntry> EntriesOf(FamilySelection selection, Shape shape) =>
        RootTraits.Generated(shape.Root) ? RootCorpus.Of(shape) : Corpus.Where(selection.Applies);

    public IReadOnlyList<ChainSpec> Chains() => [.. Walk()];

    public IEnumerable<ChainSpec> Walk() => ChainWalk.All(this);
}
