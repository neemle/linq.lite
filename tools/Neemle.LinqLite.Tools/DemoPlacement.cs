using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class DemoPlacement
{
    public static IReadOnlyList<LoadedArtifact> Place(
        IReadOnlyList<LoadedArtifact> found,
        string directory,
        string channel,
        string commit,
        List<string> problems)
    {
        var valid = found.Where(a => Accepted(a, directory, channel, commit, problems)).ToList();
        var picked = DemoArtifacts.Slots.Select(s => Pick(valid, s, directory, problems)).ToList();
        return picked.OfType<LoadedArtifact>().ToList();
    }

    public static string Where(LoadedArtifact artifact, string directory)
    {
        return $"artifact {Relative(artifact, directory)} ({artifact.Slot.Safe()})";
    }

    private static string Relative(LoadedArtifact artifact, string directory)
    {
        return Path.GetRelativePath(directory, artifact.Folder).Safe();
    }

    private static bool Accepted(
        LoadedArtifact artifact,
        string directory,
        string channel,
        string commit,
        List<string> problems)
    {
        var identity = artifact.Manifest.Identity;
        var where = Where(artifact, directory);
        var cause = identity switch
        {
            _ when !DemoArtifacts.Slots.Contains(artifact.Slot) => "is of an unknown kind and mode",
            _ when artifact.Name != identity.Mode =>
                $"is in a folder named {artifact.Name.Safe()}, but holds mode {identity.Mode.Safe()}",
            _ when identity.Channel != channel =>
                $"is for channel {identity.Channel.Safe()}, this verification is for channel {channel.Safe()}",
            _ when identity.Commit != commit =>
                $"is for commit {identity.Commit.Safe()}, this verification is for commit {commit.Safe()}",
            _ => null,
        };
        if (cause is not null)
        {
            problems.Add($"{where} {cause}");
        }

        return cause is null;
    }

    private static LoadedArtifact? Pick(
        IReadOnlyList<LoadedArtifact> valid,
        string slot,
        string directory,
        List<string> problems)
    {
        var own = valid.Where(a => a.Slot == slot).ToList();
        if (own.Count == 0)
        {
            problems.Add($"the artifact of {slot} is missing under {directory.Safe()}");
        }
        else if (own.Count > 1)
        {
            var names = string.Join(", ", own.Select(a => Relative(a, directory)));
            problems.Add($"the artifact of {slot} appears {own.Count} times ({names})");
        }

        return own.Count == 1 ? own[0] : null;
    }
}
