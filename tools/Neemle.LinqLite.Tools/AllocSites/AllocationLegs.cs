using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

// The part of the allocation gate that needs every oracle leg: an exception that no leg used is stale.
internal static class AllocationLegs
{
    public static IReadOnlyList<string> Problems(IReadOnlyList<LoadedArtifact> shards, ExceptionList exceptions)
    {
        var matches = shards.SelectMany(shard => Read(shard).Matches).Distinct().ToList();
        return StaleEntries.Of(exceptions, matches, shape => shape.Closed);
    }

    private static AllocationLeg Read(LoadedArtifact shard)
    {
        try
        {
            return ManifestFiles.ReadAll<AllocationLeg>(shard.Folder, OracleArtifacts.Alloc)[0];
        }
        catch (JsonException failure)
        {
            throw new ToolFailure(
                $"FAIL {shard.Name.Safe()}: {OracleArtifacts.Alloc} is not readable: {failure.Message.Safe()}");
        }
    }
}
