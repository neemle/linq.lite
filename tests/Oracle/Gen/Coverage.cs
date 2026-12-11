namespace LinqLite.Oracle;

public static class Coverage
{
    public static IReadOnlyList<string> Required() => Required(OracleSet.Of([]));

    public static IReadOnlyList<string> Uncovered(IEnumerable<string> droppedEntries)
    {
        var set = OracleSet.Of(droppedEntries);
        var required = Required(OracleSet.Of([]));
        var reached = ReachedBranches.From(set.Chains());
        return [.. required.Where(branch => !reached.Contains(branch))];
    }

    internal static IReadOnlyList<string> Required(OracleSet set) =>
        [.. RequiredBranches.All(set).Order(StringComparer.Ordinal)];
}
