using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class OracleAotGate
{
    public static void Run(string channel, string directory, string commit, string? needs, Action<string> publish)
    {
        var failed = NeedsResults.NotSuccessful(needs);
        if (failed.Count > 0)
        {
            throw new ToolFailure($"FAIL not every needed job succeeded: {string.Join("; ", failed)}");
        }

        var (set, placement) = OracleArtifactSet.Place(LoadedArtifact.ReadAll(directory), channel, commit);
        Fail(placement);
        publish(OracleTreeReport.Build(channel, set!.JitOn, set.AotOn));
        Fail(OracleGateChecks.Files(set));
        Fail(OracleGateChecks.Agreement(set));
        Fail(OracleGateChecks.Lines(set));
        Fail(OracleGateChecks.Equality(set));
        Fail(OracleGateChecks.Il(set));
        publish(Summary(channel, set));
    }

    private static void Fail(IReadOnlyList<string> problems)
    {
        if (problems.Count > 0)
        {
            throw new ToolFailure(string.Join('\n', problems.Select(p => $"FAIL {p}")));
        }
    }

    private static string Summary(string channel, OracleArtifactSet set)
    {
        var records = OracleCounts.Records(OracleGateChecks.CountsOf(set.JitOn));
        var text = new StringBuilder($"oracle-aot {channel}: the generator printed {records} records\n");
        foreach (var artifact in set.All)
        {
            var lines = OracleCounts.Lines(artifact.PathOf(OracleArtifacts.Output));
            var counts = OracleGateChecks.CountsOf(artifact);
            text.Append($"  {artifact.Slot}: {lines} records, generator counts {counts}\n");
            artifact.Manifest.Files.ToList().ForEach(f => text.Append($"    {f.Path} {f.Bytes} bytes\n"));
        }

        text.Append($"oracle-aot {channel}: NativeAOT on identical to JIT on and to NativeAOT off\n");
        return text.ToString();
    }
}
