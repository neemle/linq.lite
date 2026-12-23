using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class OracleShardCoverage
{
    private const string NoShard = "no shard";

    public static IEnumerable<string> Label(LoadedArtifact artifact)
    {
        var shard = OracleShardLine.Read(File.ReadAllText(artifact.PathOf(OracleArtifacts.Gen)));
        var printed = shard is null ? null : OracleShardLine.Text(shard);
        var recorded = artifact.Fact(OracleArtifacts.ShardFact);
        if (recorded != printed)
        {
            var packed = (recorded ?? NoShard).Safe();
            yield return $"{artifact.Slot}: the manifest records {packed}, the gen file prints {printed ?? NoShard}";
        }
    }

    public static void Require(IReadOnlyList<LoadedArtifact> shards)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var repeated = shards.SelectMany(Records).Where(record => !seen.Add(record)).ToList();
        if (repeated.Count > 0)
        {
            var first = $"{repeated.Count} records appear more than once in the outputs, the first is";
            throw new ToolFailure($"FAIL {first} {repeated[0].Safe()}");
        }
    }

    private static IEnumerable<string> Records(LoadedArtifact artifact)
    {
        var text = File.ReadAllText(artifact.PathOf(OracleArtifacts.Output));
        return text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split('\t')[0]);
    }
}
