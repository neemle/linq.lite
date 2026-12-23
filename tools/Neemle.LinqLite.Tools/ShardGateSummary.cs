using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class ShardGateSummary
{
    public static string Text(string channel, IReadOnlyList<string> projects, IReadOnlyList<ShardManifest> manifests)
    {
        var text = new StringBuilder();
        foreach (var project in projects)
        {
            var group = ShardGate.Of(channel, project, manifests);
            var numbers = group.Select(s => s.Listed).Distinct();
            var listed = string.Join(", ", numbers);
            var run = group.Sum(s => s.Totals.Total);
            text.Append(CultureInfo.InvariantCulture, $"- {project.Safe()}: test cases listed {listed}, ");
            text.Append(CultureInfo.InvariantCulture, $"test cases run {run}, legs {group.Count}\n");
        }

        return text.ToString();
    }
}
