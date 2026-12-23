using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed record OracleArtifactSet(LoadedArtifact JitOn, LoadedArtifact AotOff, LoadedArtifact AotOn)
{
    public IReadOnlyList<LoadedArtifact> All => [JitOn, AotOff, AotOn];

    public static (OracleArtifactSet? Set, IReadOnlyList<string> Problems) Place(
        IReadOnlyList<LoadedArtifact> found,
        string channel,
        string commit)
    {
        var problems = new List<string>();
        var valid = found.Where(a => Accepted(a, channel, commit, problems)).ToList();
        var picked = OracleArtifacts.Slots.Select(s => Pick(valid, s, problems)).ToList();
        if (problems.Count > 0)
        {
            return (null, problems);
        }

        return (new OracleArtifactSet(picked[0]!, picked[1]!, picked[2]!), problems);
    }

    private static bool Accepted(LoadedArtifact artifact, string channel, string commit, List<string> problems)
    {
        var identity = artifact.Manifest.Identity;
        var where = $"artifact {artifact.Name.Safe()} ({artifact.Slot.Safe()})";
        if (!OracleArtifacts.Slots.Contains(artifact.Slot))
        {
            problems.Add($"{where} is of an unknown kind and mode");
        }
        else if (identity.Channel != channel)
        {
            var other = identity.Channel.Safe();
            problems.Add($"{where} is for channel {other}, this gate is for channel {channel.Safe()}");
        }
        else if (identity.Commit != commit)
        {
            problems.Add($"{where} is for commit {identity.Commit.Safe()}, this gate is for commit {commit.Safe()}");
        }
        else
        {
            return true;
        }

        return false;
    }

    private static LoadedArtifact? Pick(IReadOnlyList<LoadedArtifact> valid, string slot, List<string> problems)
    {
        var own = valid.Where(a => a.Slot == slot).ToList();
        if (own.Count == 0)
        {
            problems.Add($"the artifact of {slot} is missing");
        }
        else if (own.Count > 1)
        {
            var names = string.Join(", ", own.Select(a => a.Name.Safe()));
            problems.Add($"the artifact of {slot} appears {own.Count} times ({names})");
        }

        return own.Count == 1 ? own[0] : null;
    }
}
