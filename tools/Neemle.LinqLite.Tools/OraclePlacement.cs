using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class OraclePlacement
{
    private const int MaxShards = 256;

    public static (IReadOnlyList<IReadOnlyList<LoadedArtifact>> Shards, IReadOnlyList<string> Problems) Place(
        IReadOnlyList<LoadedArtifact> found,
        OracleGateInput input,
        IReadOnlyList<string> slots)
    {
        var problems = new List<string>();
        var valid = found.Where(a => Accepted(a, input, slots, problems)).ToList();
        if (input.Only is { } only)
        {
            problems.AddRange(valid.Where(a => ShardOf(a) != only).Select(a => Foreign(a, only)));
            var own = Own(valid, slots, only, problems);
            return (problems.Count > 0 ? [] : [own], problems);
        }

        var counts = valid.Select(a => ShardOf(a).Count).Distinct().Order().ToList();
        if (counts.Count > 1)
        {
            problems.Add($"the artifacts disagree on the number of shards ({string.Join(", ", counts)})");
            return ([], problems);
        }

        var count = counts.Count == 0 ? 1 : counts[0];
        var shards = Enumerable.Range(0, count)
            .Select(index => Own(valid, slots, new ShardSpec(index, count), problems))
            .ToList();
        return (problems.Count > 0 ? [] : shards, problems);
    }

    private static string Foreign(LoadedArtifact artifact, ShardSpec only)
    {
        var other = OracleShardLine.Text(ShardOf(artifact));
        return $"artifact {artifact.Name.Safe()} is of shard {other}, this gate reads {OracleShardLine.Text(only)}";
    }

    private static ShardSpec ShardOf(LoadedArtifact artifact)
    {
        var text = artifact.Fact(OracleArtifacts.ShardFact);
        var shard = text is null ? OracleShardLine.Whole : ShardSpec.Parse(text);
        return shard.Count <= MaxShards
            ? shard
            : throw new ToolFailure($"'{text}' declares more than {MaxShards} shards, the jobs of one matrix");
    }

    private static bool Accepted(
        LoadedArtifact artifact,
        OracleGateInput input,
        IReadOnlyList<string> slots,
        List<string> problems)
    {
        var identity = artifact.Manifest.Identity;
        var where = $"artifact {artifact.Name.Safe()} ({artifact.Slot.Safe()})";
        if (!slots.Contains(artifact.Slot))
        {
            problems.Add($"{where} is of an unknown kind and mode");
        }
        else if (identity.Channel != input.Channel)
        {
            var other = identity.Channel.Safe();
            problems.Add($"{where} is for channel {other}, this gate is for channel {input.Channel.Safe()}");
        }
        else if (identity.Commit != input.Commit)
        {
            var other = identity.Commit.Safe();
            problems.Add($"{where} is for commit {other}, this gate is for commit {input.Commit.Safe()}");
        }
        else
        {
            return Readable(artifact, where, problems);
        }

        return false;
    }

    private static bool Readable(LoadedArtifact artifact, string where, List<string> problems)
    {
        try
        {
            ShardOf(artifact);
            return true;
        }
        catch (ToolFailure failure)
        {
            problems.Add($"{where} names no shard: {failure.Message.Safe()}");
            return false;
        }
    }

    private static IReadOnlyList<LoadedArtifact> Own(
        IReadOnlyList<LoadedArtifact> valid,
        IReadOnlyList<string> slots,
        ShardSpec shard,
        List<string> problems)
    {
        var mine = valid.Where(a => ShardOf(a) == shard).ToList();
        var label = shard.Count == 1 ? string.Empty : $" for shard {OracleShardLine.Text(shard)}";
        return slots.Select(slot => Pick(mine, slot, label, problems)).OfType<LoadedArtifact>().ToList();
    }

    private static LoadedArtifact? Pick(
        IReadOnlyList<LoadedArtifact> valid,
        string slot,
        string label,
        List<string> problems)
    {
        var own = valid.Where(a => a.Slot == slot).ToList();
        if (own.Count == 0)
        {
            problems.Add($"the artifact of {slot}{label} is missing");
        }
        else if (own.Count > 1)
        {
            var names = string.Join(", ", own.Select(a => a.Name.Safe()));
            problems.Add($"the artifact of {slot}{label} appears {own.Count} times ({names})");
        }

        return own.Count == 1 ? own[0] : null;
    }
}
