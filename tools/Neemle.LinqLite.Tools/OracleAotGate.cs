using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static partial class OracleAotGate
{
    private static readonly string[] NeededJobs = ["oracle", "oracle-aot-leg"];

    public static void Run(string channel, string directory, string commit, string? needs, Action<string> publish)
    {
        var failed = NotSuccessful(needs).Concat(Unnamed(needs)).ToList();
        if (failed.Count > 0)
        {
            throw new ToolFailure($"FAIL not every needed job succeeded: {Described(failed)}");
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

    private static string Described(IReadOnlyList<string> failed)
    {
        var plain = failed.All(f => KnownFailure().IsMatch(f));
        var text = string.Join("; ", failed);
        return plain ? text : text.Safe();
    }

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_-]*: (failure|cancelled|skipped|no result|not in the needs results)$")]
    private static partial Regex KnownFailure();

    private static IEnumerable<string> Unnamed(string? needs)
    {
        using var document = JsonDocument.Parse(needs!);
        var root = document.RootElement;
        var absent = NeededJobs.Where(j => !root.TryGetProperty(j, out _));
        return absent.Select(j => $"{j}: not in the needs results").ToList();
    }

    private static IReadOnlyList<string> NotSuccessful(string? needs)
    {
        try
        {
            return NeedsResults.NotSuccessful(needs);
        }
        catch (JsonException failure)
        {
            throw new ToolFailure($"FAIL the needs results are not valid JSON: {failure.Message.Safe()}");
        }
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
        var text = new StringBuilder($"oracle-aot {channel.Safe()}: the generator printed {records} records\n");
        foreach (var artifact in set.All)
        {
            var lines = OracleCounts.Lines(artifact.PathOf(OracleArtifacts.Output));
            var counts = OracleGateChecks.CountsOf(artifact);
            text.Append($"  {artifact.Slot}: {lines} records, generator counts {counts}\n");
            text.Append($"    {OracleArtifacts.ProgramFact} {artifact.Fact(OracleArtifacts.ProgramFact).Safe()}\n");
            foreach (var file in artifact.Manifest.Files)
            {
                text.Append($"    {file.Path.Safe()} {file.Bytes} bytes sha256 {file.Sha256.Safe()}\n");
            }
        }

        text.Append($"oracle-aot {channel.Safe()}: NativeAOT on identical to JIT on and to NativeAOT off\n");
        return text.ToString();
    }
}
