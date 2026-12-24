using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class OracleShardCoverage
{
    private const string NoShard = "no shard";
    private const string NoRecord = "holds no record id with a result";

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

    public static void Require(IReadOnlyList<LoadedArtifact> shards, IReadOnlySet<string>? whole)
    {
        var outputs = shards.Select(a => (a.Slot, Lines: Lines(a))).ToList();
        OracleGateChecks.Require(outputs
            .SelectMany((o, i) => Unnamed(o.Lines)
                .Select(n => $"{OracleShardLine.Prefix(i, shards.Count)}{o.Slot}: output line {n} {NoRecord}"))
            .ToList());
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var repeated = outputs.SelectMany(o => o.Lines.Select(Id)).Where(id => !seen.Add(id)).ToList();
        if (repeated.Count > 0)
        {
            var first = $"{repeated.Count} records appear more than once in the outputs, the first is";
            throw new ToolFailure($"FAIL {first} {repeated[0].Safe()}");
        }

        if (whole is not null)
        {
            OracleGateChecks.Require(Differences(whole, seen));
        }
    }

    private static IReadOnlyList<string> Differences(IReadOnlySet<string> whole, IReadOnlySet<string> seen)
    {
        return
        [
            .. Named(whole.Except(seen), "records of the unsharded generator are in no output"),
            .. Named(seen.Except(whole), "records of the outputs are unknown to the unsharded generator"),
        ];
    }

    private static IEnumerable<string> Named(IEnumerable<string> ids, string cause)
    {
        var all = ids.Order(StringComparer.Ordinal).ToList();
        if (all.Count > 0)
        {
            yield return $"{all.Count} {cause}, the first is {all[0].Safe()}";
        }
    }

    private static string[] Lines(LoadedArtifact artifact)
    {
        var lines = File.ReadAllText(artifact.PathOf(OracleArtifacts.Output)).Split('\n');
        var kept = lines[^1].Length == 0 ? lines[..^1] : lines;
        return kept.Select(l => l.TrimEnd('\r')).ToArray();
    }

    private static IEnumerable<int> Unnamed(string[] lines)
    {
        return Enumerable.Range(0, lines.Length).Where(i => !Named(lines[i])).Select(i => i + 1);
    }

    private static bool Named(string line)
    {
        var tab = line.IndexOf('\t');
        return tab > 0 && tab < line.Length - 1 && !string.IsNullOrWhiteSpace(line[..tab]);
    }

    private static string Id(string line)
    {
        return line[..line.IndexOf('\t')];
    }
}
