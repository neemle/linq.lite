using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record ShardManifest(
    ShardIdentity Identity,
    ShardSpec Shard,
    ShardListing Listing,
    ShardSelection Selection,
    RunTotals Totals)
{
    [JsonIgnore]
    public int Index => Shard.Index;

    [JsonIgnore]
    public int Listed => Listing.Count;

    [JsonIgnore]
    public string Digest => Listing.Digest;

    [JsonIgnore]
    public int Selected => Selection.Count;

    public static ShardManifest Of(
        ShardIdentity identity,
        ShardSpec shard,
        IReadOnlyList<TestCase> listing,
        IReadOnlyList<TestCase> selected,
        RunTotals totals)
    {
        var listed = new ShardListing(
            listing.Count,
            ListingDigest.Of(listing),
            NameDigest.Of(listing.Select(c => c.DisplayName)));
        var chosen = new ShardSelection(selected.Count, NameDigest.Of(selected.Select(c => c.DisplayName)));
        return new ShardManifest(identity, shard, listed, chosen, totals);
    }
}
