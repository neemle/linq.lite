using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class ShardGate
{
    public static IReadOnlyList<string> Problems(
        string channel,
        IReadOnlyList<string> projects,
        IReadOnlyList<ShardManifest> manifests)
    {
        var problems = new List<string>(Foreign(channel, projects, manifests));
        foreach (var project in projects)
        {
            var group = Of(channel, project, manifests);
            problems.AddRange(group.Count == 0
                ? [$"{project.Safe()}: no shard manifest was found"]
                : ShardChecks.Problems(group).Select(p => $"{project.Safe()}: {p}"));
        }

        return problems;
    }

    public static IReadOnlyList<ShardManifest> Of(
        string channel,
        string project,
        IReadOnlyList<ShardManifest> manifests)
    {
        return manifests.Where(m => m.Identity.Project == project && m.Identity.Channel == channel).ToList();
    }

    private static IEnumerable<string> Foreign(
        string channel,
        IReadOnlyList<string> projects,
        IReadOnlyList<ShardManifest> manifests)
    {
        foreach (var manifest in manifests)
        {
            var who = $"a manifest of project {manifest.Identity.Project.Safe()} shard {manifest.Index}";
            if (!projects.Contains(manifest.Identity.Project))
            {
                yield return $"{who} is not of an expected project";
            }
            else if (manifest.Identity.Channel != channel)
            {
                var found = manifest.Identity.Channel.Safe();
                yield return $"{who} is of channel {found}, this gate is of channel {channel.Safe()}";
            }
        }
    }
}
