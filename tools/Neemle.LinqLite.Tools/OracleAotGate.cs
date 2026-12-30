using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class OracleAotGate
{
    private static readonly string[] NeededJobs = ["oracle", "oracle-aot-leg"];

    public static void Run(string channel, string directory, string commit, string? needs, Action<string> publish)
    {
        Run(new OracleGateInput(channel, directory, commit, needs), publish);
    }

    public static void Run(OracleGateInput input, Action<string> publish)
    {
        OracleNeeds.Require(input.Needs, NeededJobs);
        var found = LoadedArtifact.ReadAll(input.Directory);
        var (placed, placement) = OraclePlacement.Place(found, input, OracleArtifacts.Slots);
        OracleGateChecks.Require(placement);
        var sets = placed.Select(OracleArtifactSet.Of).ToList();
        for (var i = 0; i < sets.Count; i++)
        {
            var shard = OracleShardLine.Prefix(i, sets.Count);
            publish(shard + OracleTreeReport.Build(input.Channel, sets[i].JitOn, sets[i].AotOn));
        }

        Check(sets, OracleGateChecks.Files);
        Check(sets, set => set.All.SelectMany(OracleShardCoverage.Label).ToList());
        Check(sets, OracleGateChecks.Agreement);
        Check(sets, OracleGateChecks.Switches);
        Check(sets, OracleGateChecks.Lines);
        Check(sets, OracleGateChecks.Equality);
        Check(sets, OracleGateChecks.Il);
        var jit = sets.Select(s => s.JitOn).ToList();
        OracleShardSums.Require(input.WholeGen, jit);
        OracleShardCoverage.Require(jit, OracleRecordIds.Whole(input));
        publish(Summary(input.Channel, sets));
    }

    private static void Check(
        IReadOnlyList<OracleArtifactSet> sets,
        Func<OracleArtifactSet, IReadOnlyList<string>> check)
    {
        var problems = sets.SelectMany((set, i) => check(set).Select(p => OracleShardLine.Prefix(i, sets.Count) + p));
        OracleGateChecks.Require(problems.ToList());
    }

    private static string Summary(string channel, IReadOnlyList<OracleArtifactSet> sets)
    {
        var records = sets.Sum(s => OracleCounts.Records(OracleGateChecks.CountsOf(s.JitOn)));
        var text = new StringBuilder($"oracle-aot {channel.Safe()}: the generator printed {records} records\n");
        for (var i = 0; i < sets.Count; i++)
        {
            if (sets.Count > 1)
            {
                text.Append($"  shard {OracleShardLine.Text(new ShardSpec(i, sets.Count))}\n");
            }

            foreach (var artifact in sets[i].All)
            {
                Describe(text, artifact);
            }
        }

        text.Append($"oracle-aot {channel.Safe()}: NativeAOT on identical to JIT on and to NativeAOT off\n");
        return text.ToString();
    }

    private static void Describe(StringBuilder text, LoadedArtifact artifact)
    {
        var lines = OracleCounts.Lines(artifact.PathOf(OracleArtifacts.Output));
        var counts = OracleGateChecks.CountsOf(artifact);
        text.Append($"  {artifact.Slot}: {lines} records, generator counts {counts}\n");
        text.Append($"    {OracleArtifacts.ProgramFact} {artifact.Fact(OracleArtifacts.ProgramFact).Safe()}\n");
        text.Append($"    {OracleArtifacts.Switch}={artifact.Fact(OracleArtifacts.SwitchFact).Safe()}\n");
        foreach (var file in artifact.Manifest.Files)
        {
            text.Append($"    {file.Path.Safe()} {file.Bytes} bytes sha256 {file.Sha256.Safe()}\n");
        }
    }
}
