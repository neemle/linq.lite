using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The shapes that generator on does not make strictly better than off. A list only: it fails no run.
internal static class NotBetter
{
    private const int Worse = 0;
    private const int Equal = 1;
    private const int Zero = 2;

    private static readonly string[] Words = ["worse", "equal", "equal at 0 B, best possible"];

    // The platform of a run: the runtime and, where the architecture is known, the architecture.
    public static string Platform(string runtime, string? architecture)
    {
        var named = architecture == "X64" ? "x86-64" : architecture;
        return string.IsNullOrEmpty(named) ? runtime : $"{runtime} {named}";
    }

    public static string Bytes(string heading, IEnumerable<ShapePair> pairs)
    {
        const string Rule = "Not listed: fewer bytes with the generator on than off.";
        return Markdown($"{heading}, bytes per call", Rule, pairs.ToList(), true);
    }

    public static string Instructions(string heading, IEnumerable<ShapePair> pairs)
    {
        const string Rule = "Not listed: at least one instruction per call fewer with the generator on. Worse is on "
            + "above off in the raw count, as the gate reads it, also where the rounded figures look alike.";
        return Markdown($"{heading}, instructions per call", Rule, pairs.ToList(), false);
    }

    private static string Markdown(string heading, string rule, List<ShapePair> pairs, bool bytes)
    {
        var listed = pairs.Where(pair => pair.Off - pair.On < pair.Calls)
            .OrderBy(pair => Kind(pair, bytes))
            .ToList();
        List<string> lines =
        [
            "",
            $"#### Not strictly better: {heading}",
            "",
            $"{rule} This list fails no run.",
            "",
            Counts(listed, pairs, bytes),
        ];
        if (listed.Count > 0)
        {
            lines.AddRange(["", "| scenario | platform | off | on | verdict |", "|---|---|---|---|---|"]);
            lines.AddRange(listed.Select(pair => Row(pair, bytes)));
        }

        return string.Join('\n', lines) + "\n";
    }

    private static int Kind(ShapePair pair, bool bytes)
    {
        if (pair.On > pair.Off)
        {
            return Worse;
        }

        return bytes && pair.Off == 0 && pair.On == 0 ? Zero : Equal;
    }

    private static string Counts(List<ShapePair> listed, List<ShapePair> pairs, bool bytes)
    {
        var shapes = $"Listed: {Shapes(listed)} of {Shapes(pairs)} shapes";
        var verdicts = listed.GroupBy(pair => Kind(pair, bytes)).Select(g => $"{g.Count()} {Words[g.Key]}");
        var refused = Shapes(listed.Where(pair => DemoScenario.IsRefused(pair.Name)));
        return listed.Count == 0
            ? $"{shapes}."
            : $"{shapes}. Rows: {string.Join("; ", verdicts)}. Refused shapes among them: {refused}.";
    }

    private static int Shapes(IEnumerable<ShapePair> pairs)
    {
        return pairs.Select(pair => pair.Name).Distinct().Count();
    }

    private static string Row(ShapePair pair, bool bytes)
    {
        var verdict = Words[Kind(pair, bytes)] + (DemoScenario.IsRefused(pair.Name) ? ", refused" : "");
        return $"| {pair.Name} | {pair.Platform} | {Figure(pair.Off, pair.Calls, bytes)} "
            + $"| {Figure(pair.On, pair.Calls, bytes)} | {verdict} |";
    }

    private static string Figure(long sum, long calls, bool bytes)
    {
        return FixedFormat.Format(sum / (double)calls, bytes ? 0 : 1);
    }
}
