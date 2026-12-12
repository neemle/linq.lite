namespace LinqLite.Oracle;

internal static class ChainGroups
{
    public static bool Rowed(ChainFamily family) => family is not (ChainFamily.Table or ChainFamily.Twice
        or ChainFamily.Nested or ChainFamily.Recursive or ChainFamily.Configuring);

    public static IReadOnlyList<ChainGroup> From(IEnumerable<ChainSpec> chains) =>
    [
        .. chains.GroupBy(Key).Select(bucket =>
            new ChainGroup(bucket.First().Group, Rowed(bucket.First().Family), [.. bucket])),
    ];

    private static string Key(ChainSpec chain) =>
        Rowed(chain.Family) ? chain.Group + "/" + chain.Shape.IdText : chain.Id;
}
