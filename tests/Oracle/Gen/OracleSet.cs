namespace LinqLite.Oracle;

internal sealed record OracleSet(IReadOnlyList<CorpusEntry> Corpus, IReadOnlyList<FamilySelection> Families)
{
    public static OracleSet Default { get; } = Of(Sampling.Cap, []);

    public static OracleSet Of(int cap, IEnumerable<string> droppedEntries)
    {
        var kept = LinqLite.Oracle.Corpus.Entries.Where(entry => !droppedEntries.Contains(entry.Name));
        return new OracleSet([.. kept], FamilySelections.All(cap, ChainWalk.TableShapes()));
    }

    public IReadOnlyList<ChainSpec> Chains() => ChainWalk.All(this);
}
