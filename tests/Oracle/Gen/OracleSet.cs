using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record OracleSet(IReadOnlyList<CorpusEntry> Corpus, IReadOnlyList<FamilySelection> Families)
{
    public static OracleSet Default { get; } = Of([]);

    public static OracleSet Of(IEnumerable<string> droppedEntries) =>
        Of(ChainWalk.TableShapes(), droppedEntries);

    public static OracleSet Of(IReadOnlyList<Shape> table, IEnumerable<string> droppedEntries)
    {
        var kept = LinqLite.Oracle.Corpus.Entries.Where(entry => !droppedEntries.Contains(entry.Name));
        return new OracleSet([.. kept], FamilySelections.All(table));
    }

    public IEnumerable<CorpusEntry> EntriesOf(FamilySelection selection, Shape shape) =>
        selection.Family == ChainFamily.Later ? LaterCorpus.Of(shape)
        : RootTraits.Generated(shape.Root) ? RootCorpus.Of(shape)
        : Corpus.Where(selection.Applies);

    public IReadOnlyList<ChainSpec> Chains() => ChainWalk.All(this);
}
