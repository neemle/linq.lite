namespace LinqLite.Oracle;

internal sealed record OracleSet(IReadOnlyList<CorpusEntry> Corpus, IReadOnlyList<FamilySelection> Families)
{
    public static OracleSet Of(int cap, IEnumerable<string> droppedEntries) =>
        new([.. LinqLite.Oracle.Corpus.Entries.Where(entry => !droppedEntries.Contains(entry.Name))], FamilySelections.All(cap, ChainWalk.TableShapes()));

    public static OracleSet Default { get; } = Of(Sampling.Cap, []);

    public IReadOnlyList<ChainSpec> Chains() => ChainWalk.All(this);
}
