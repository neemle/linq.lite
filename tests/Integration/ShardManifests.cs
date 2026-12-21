using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal static class ShardManifests
{
    public static List<ShardManifest> Complete(IReadOnlyList<TestCase> listing, int count)
    {
        var digest = ListingDigest.Of(listing);
        return Enumerable.Range(0, count).Select(index => Shard(listing, new ShardSpec(index, count), digest)).ToList();
    }

    public static RunTotals Clean(int total)
    {
        return new RunTotals(total, 0, 0, 0, 0);
    }

    private static ShardManifest Shard(IReadOnlyList<TestCase> listing, ShardSpec spec, string digest)
    {
        var selected = listing.Count(c => spec.Owns(c.DisplayName));
        return new ShardManifest(spec, listing.Count, digest, selected, Clean(selected));
    }
}
