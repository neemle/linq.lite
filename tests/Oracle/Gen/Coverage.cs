namespace LinqLite.Oracle;

public static class Coverage
{
    public static IReadOnlyList<string> Required() => [.. RequiredBranches.All().Order(StringComparer.Ordinal)];

    public static IReadOnlyList<string> Uncovered(IEnumerable<string> droppedEntries)
    {
        var corpus = Corpus.Entries.Where(entry => !droppedEntries.Contains(entry.Name));
        var reached = ReachedBranches.From(ChainWalk.All(corpus));
        return [.. Required().Where(branch => !reached.Contains(branch))];
    }
}
