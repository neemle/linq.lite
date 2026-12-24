using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class UpstreamSummary
{
    private const string Fence = "```";

    public static string Text(string branch, UpstreamBuilds builds)
    {
        string[] problem = builds.Problem is { } text ? [text] : [];
        var errors = builds.Off.Errors.Concat(builds.On?.Errors ?? []).Select(error => $"- {error}");
        return Fenced([.. problem, $"upstream-linq {branch}", Sites(builds.Sites), .. errors]);
    }

    public static string Sites(UpstreamSites? sites)
    {
        if (sites is null)
        {
            return "call sites: not measured";
        }

        var refused = $"{sites.Total - sites.Intercepted} not intercepted{Reasons(sites.Reasons)}";
        return $"call sites: {sites.Total} total, {sites.Intercepted} intercepted, {refused}, "
            + $"{sites.Attributes} InterceptsLocation attributes";
    }

    private static string Reasons(IReadOnlyDictionary<string, int> reasons)
    {
        var parts = reasons
            .OrderByDescending(reason => reason.Value)
            .ThenBy(reason => reason.Key, System.StringComparer.Ordinal)
            .Select(reason => $"{reason.Key} {reason.Value}")
            .ToList();
        return parts.Count == 0 ? "" : $" ({string.Join(", ", parts)})";
    }

    private static string Fenced(IEnumerable<string> lines)
    {
        return string.Join('\n', [Fence + "text", .. lines, Fence, ""]);
    }
}
