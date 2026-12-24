using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class OracleShardSums
{
    private static readonly string[] Names = ["chains", "interceptors", "intercepted", "refused", "records"];

    public static void Require(string? wholeGen, IReadOnlyList<LoadedArtifact> shards)
    {
        if (wholeGen is not null)
        {
            OracleGateChecks.Require(Differences(Whole(wholeGen), shards));
        }
        else if (shards.Count > 1)
        {
            var cause = "the gate needs the gen file of the unsharded generator";
            throw new ToolFailure($"FAIL the artifacts are {shards.Count} shards, {cause}");
        }
    }

    private static IReadOnlyList<string> Differences(long[] whole, IReadOnlyList<LoadedArtifact> shards)
    {
        var counts = shards.Select(a => OracleCounts.Values(OracleGateChecks.CountsOf(a))).ToList();
        var sums = Names.Select((_, i) => counts.Sum(c => c[i])).ToList();
        return Names.Select((name, i) => (Name: name, Sum: sums[i], Whole: whole[i]))
            .Where(c => c.Sum != c.Whole)
            .Select(c => $"the {c.Name} of the shards sum to {c.Sum}, the unsharded generator printed {c.Whole}")
            .ToList();
    }

    private static long[] Whole(string path)
    {
        if (!File.Exists(path))
        {
            throw new ToolFailure($"FAIL the gen file of the unsharded generator is missing: {path.Safe()}");
        }

        var text = File.ReadAllText(path);
        if (OracleShardLine.Read(text) is not null)
        {
            throw new ToolFailure($"FAIL {path.Safe()} is the output of a shard, not of the unsharded generator");
        }

        return OracleCounts.Values(OracleCounts.LastLine(text));
    }
}
