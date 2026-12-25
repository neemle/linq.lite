using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class OracleJitGate
{
    private static readonly string[] NeededJobs = ["oracle-leg"];

    public static void Run(OracleGateInput input, Action<string> publish)
    {
        Run(input, publish, AllocationExceptions.All);
    }

    public static void Run(OracleGateInput input, Action<string> publish, ExceptionList exceptions)
    {
        OracleNeeds.Require(input.Needs, NeededJobs);
        var found = LoadedArtifact.ReadAll(input.Directory);
        var (placed, placement) = OraclePlacement.Place(found, input, OracleArtifacts.JitSlots);
        OracleGateChecks.Require(placement);
        var shards = placed.Select(slots => slots[0]).ToList();
        OracleGateChecks.Require(Prefixed(shards, OracleGateChecks.Files));
        OracleGateChecks.Require(Prefixed(shards, OracleShardCoverage.Label));
        OracleGateChecks.Require(Prefixed(shards, Lines));
        OracleGateChecks.Require(Prefixed(shards, OracleGateChecks.OffEqualsOn));
        OracleShardSums.Require(input.WholeGen, shards);
        OracleShardCoverage.Require(shards, OracleRecordIds.Whole(input));
        OracleGateChecks.Require(AllocationLegs.Problems(shards, exceptions));
        publish(Summary(input.Channel, shards));
    }

    private static IReadOnlyList<string> Prefixed(
        IReadOnlyList<LoadedArtifact> shards,
        Func<LoadedArtifact, IEnumerable<string>> check)
    {
        return shards
            .SelectMany((a, i) => check(a).Select(p => OracleShardLine.Prefix(i, shards.Count) + p))
            .ToList();
    }

    private static IEnumerable<string> Lines(LoadedArtifact artifact)
    {
        var records = OracleCounts.Records(OracleGateChecks.CountsOf(artifact));
        return OracleGateChecks.Lines([artifact], records);
    }

    private static string Summary(string channel, IReadOnlyList<LoadedArtifact> shards)
    {
        var counts = shards.Select(OracleGateChecks.CountsOf).ToList();
        var records = counts.Sum(OracleCounts.Records);
        var text = new StringBuilder($"oracle {channel.Safe()}: {records} records, shards: {shards.Count}\n");
        for (var i = 0; i < counts.Count; i++)
        {
            var shard = OracleShardLine.Text(new ShardSpec(i, counts.Count));
            text.Append($"  shard {shard}: generator counts {counts[i]}\n");
        }

        text.Append($"oracle {channel.Safe()}: every shard is present and their counts add up to the whole program, "
            + "off equals on\n");
        return text.ToString();
    }
}
