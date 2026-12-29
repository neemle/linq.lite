using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

// The chain reports of the generator in a build log, read per shape method.
internal static class StrictReports
{
    private const string Taken = "LQL0001";

    private static readonly Regex Report = new(
        @"(?<file>[A-Za-z0-9]+\.cs)\((?<line>[0-9]+),[0-9]+\): warning (?<id>LQL0001|LQL0002|LQL0102): "
        + @"(?<text>[^\r\n]*?)(?: \[[^\]\r\n]*proj\])?\r?$",
        RegexOptions.Multiline | RegexOptions.CultureInvariant);

    public static IReadOnlyList<StrictOutcome> Outcomes(
        IReadOnlyList<StrictPair> pairs, IReadOnlyList<ShapeMethod> methods, IReadOnlyList<string> shapes)
    {
        return pairs.Skip(1).Aggregate(
            Outcomes(pairs[0].On.Log, methods, shapes),
            (first, pair) => Compared(first, Outcomes(pair.On.Log, methods, shapes), pair.Runtime));
    }

    public static IReadOnlyList<StrictOutcome> Outcomes(
        string log, IReadOnlyList<ShapeMethod> methods, IEnumerable<string> shapes)
    {
        var reports = Report.Matches(log)
            .Select(match => (Shape: Owner(methods, match), Id: match.Groups["id"].Value,
                Text: match.Groups["text"].Value))
            .ToLookup(report => report.Shape, report => (report.Id, report.Text));
        return shapes.Select(shape => Outcome(shape, reports[shape].ToList())).ToList();
    }

    private static IReadOnlyList<StrictOutcome> Compared(
        IReadOnlyList<StrictOutcome> first, IReadOnlyList<StrictOutcome> other, string runtime)
    {
        return first.Zip(other, (one, two) => one.Taken == two.Taken
                ? one
                : one with { Differs = $"{runtime} {(two.Taken ? "takes" : "leaves")} it: {two.Note}" })
            .ToList();
    }

    private static StrictOutcome Outcome(string shape, List<(string Id, string Text)> reports)
    {
        if (reports.Count == 0)
        {
            return new StrictOutcome(shape, false, "no report of the generator");
        }

        var refused = reports.Where(report => report.Id != Taken).Select(report => report.Text).ToList();
        return refused.Count == 0
            ? new StrictOutcome(shape, true, reports[0].Text)
            : new StrictOutcome(shape, false, refused[0]);
    }

    private static string Owner(IReadOnlyList<ShapeMethod> methods, Match report)
    {
        var line = int.Parse(report.Groups["line"].Value, CultureInfo.InvariantCulture);
        var file = report.Groups["file"].Value;
        return methods.Where(method => method.File == file && method.Line <= line)
            .MaxBy(method => method.Line)?.Name ?? "";
    }
}
