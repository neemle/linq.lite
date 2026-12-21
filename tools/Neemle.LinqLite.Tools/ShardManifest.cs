using System.Text.Json.Serialization;

namespace Neemle.LinqLite.Tools;

internal sealed record ShardManifest(ShardSpec Shard, int Listed, string Digest, int Selected, RunTotals Totals)
{
    [JsonIgnore]
    public int Index => Shard.Index;
}
