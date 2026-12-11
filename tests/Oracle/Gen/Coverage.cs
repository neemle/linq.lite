namespace LinqLite.Oracle;

public static class Coverage
{
    public static IReadOnlyList<string> Required(int? cap = null) => Required(OracleSet.Of(cap, []));

    public static IReadOnlyList<string> Uncovered(IEnumerable<string> droppedEntries, int? cap = null)
    {
        var set = OracleSet.Of(cap, droppedEntries);
        var required = Required(OracleSet.Of(cap, []));
        var reached = ReachedBranches.From(set.Chains());
        return [.. required.Where(branch => !reached.Contains(branch))];
    }

    internal static IReadOnlyList<string> Required(OracleSet set) =>
        [.. RequiredBranches.All(set).Order(StringComparer.Ordinal)];
}
