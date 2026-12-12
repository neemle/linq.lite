namespace LinqLite.Oracle;

internal sealed record OracleSet(IReadOnlyList<CorpusEntry> Corpus, IReadOnlyList<FamilySelection> Families)
{
    public static OracleSet Default { get; } = Of(Dropped());

    public static OracleSet Of(IEnumerable<string> droppedEntries) =>
        Of(ChainWalk.TableShapes(), droppedEntries);

    public static OracleSet Of(IReadOnlyList<Shape> table, IEnumerable<string> droppedEntries)
    {
        var kept = LinqLite.Oracle.Corpus.Entries.Where(entry => !droppedEntries.Contains(entry.Name));
        return new OracleSet([.. kept], FamilySelections.All(table));
    }

    private static List<string> Dropped() =>
        [.. LinqLite.Oracle.Corpus.Entries.Select(entry => entry.Name).Where(name => name != "n5")];

    public IReadOnlyList<ChainSpec> Chains() => ChainWalk.All(this);
}
