using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal static class ShardManifests
{
    public static ShardIdentity Own { get; } = new("Integration", "10.0.x");

    public static List<ShardManifest> Complete(IReadOnlyList<TestCase> listing, int count)
    {
        return Complete(listing, count, Own);
    }

    public static List<ShardManifest> Complete(IReadOnlyList<TestCase> listing, int count, ShardIdentity identity)
    {
        var specs = Enumerable.Range(0, count).Select(index => new ShardSpec(index, count));
        return specs.Select(spec => Shard(listing, spec, identity)).ToList();
    }

    public static RunTotals Clean(int total)
    {
        return new RunTotals(total, 0, 0, 0, 0);
    }

    private static ShardManifest Shard(IReadOnlyList<TestCase> listing, ShardSpec spec, ShardIdentity identity)
    {
        var selected = listing.Where(c => spec.Owns(c.DisplayName)).ToList();
        return ShardManifest.Of(identity, spec, listing, selected, Clean(selected.Count));
    }
}
