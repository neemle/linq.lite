using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class UpstreamSummary
{
    private const int MaxLines = 200;

    private const string Fence = "```";

    private const string OnlyOn = "failed only with the generator on";

    public static string Text(UpstreamResult result)
    {
        string[] problem = result.Builds.Problem is { } text ? [text] : [];
        string[] lines =
        [
            .. problem,
            Head(result.Head),
            Sites(result.Builds.Sites),
            $"tests with the generator on: {Tests(result.Tests?.On, result.Builds)}",
            $"tests with the generator off: {Tests(result.Tests?.Off, result.Builds)}",
            .. Errors(result.Builds),
            .. result.Tests is { } tests ? Lists(tests) : [],
        ];
        return string.Join('\n', [Fence + "text", .. lines, Fence, ""]);
    }

    private static string Head(UpstreamHead head)
    {
        return $"upstream-linq {head.Branch}: dotnet/runtime {head.Runtime}, dotnet/arcade {head.Arcade}, "
            + $"SDK {head.Sdk}, package {head.Package}, repository {head.Repository}";
    }

    private static string Sites(UpstreamSites? sites)
    {
        if (sites is null)
        {
            return "call sites: not measured";
        }

        var refused = $"{sites.Total - sites.Intercepted} not intercepted{Reasons(sites.Reasons)}";
        return $"call sites: {sites.Total} total, {sites.Intercepted} intercepted, {refused}, "
            + $"{sites.Attributes} InterceptsLocation attributes";
    }

    private static string Tests(UpstreamTally? tally, UpstreamBuilds builds)
    {
        if (tally is null)
        {
            return $"not run: {builds.Problem}";
        }

        var least = tally.NotRunIsLowerBound ? "at least " : "";
        var rest = $"{least}{tally.NotRun.Values.Sum()} not run{Reasons(tally.NotRun)}";
        return $"{tally.Passed} passed, {tally.Failed} failed, {rest}";
    }

    private static string Reasons(IReadOnlyDictionary<string, int> reasons)
    {
        var parts = reasons
            .OrderByDescending(reason => reason.Value)
            .ThenBy(reason => reason.Key, StringComparer.Ordinal)
            .Select(reason => $"{UpstreamText.OneLine(reason.Key)} {reason.Value}")
            .ToList();
        return parts.Count == 0 ? "" : $" ({string.Join(", ", parts)})";
    }

    private static IEnumerable<string> Errors(UpstreamBuilds builds)
    {
        return builds.Off.Errors.Concat(builds.On?.Errors ?? []).Select(Item);
    }

    private static IEnumerable<string> Lists(UpstreamComparison tests)
    {
        return
        [
            $"{OnlyOn}: {tests.OnlyOn.Count}, {tests.Unclassified} {UpstreamClassified.None}",
            .. Capped(tests.OnlyOn.Select(failure => $"[{failure.Class}] {failure.Name}")),
            .. List("failed with the generator on and off", tests.Both),
            .. List("failed only with the generator off", tests.OnlyOff),
            .. List("classified, but no longer failing", tests.NoLongerFailing),
        ];
    }

    private static IEnumerable<string> List(string title, IReadOnlyList<string> names)
    {
        return [$"{title}: {names.Count}", .. Capped(names)];
    }

    private static IEnumerable<string> Capped(IEnumerable<string> names)
    {
        var all = names.ToList();
        string[] rest = all.Count > MaxLines ? [$"- and {all.Count - MaxLines + 1} more, in result.json"] : [];
        return all.Take(rest.Length == 0 ? MaxLines : MaxLines - 1).Select(Item).Concat(rest);
    }

    private static string Item(string text)
    {
        return $"- {UpstreamText.OneLine(text)}";
    }
}
