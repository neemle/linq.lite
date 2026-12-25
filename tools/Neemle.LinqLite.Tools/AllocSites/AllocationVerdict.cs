using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed record AllocationVerdict(
    ImmutableArray<string> Undecided,
    ImmutableArray<string> Ambiguous,
    ImmutableArray<string> Unclassified,
    ImmutableArray<string> Uncovered,
    ImmutableArray<EntryMatch> Matches)
{
    public bool Clean => Undecided.IsEmpty && Ambiguous.IsEmpty && Unclassified.IsEmpty && Uncovered.IsEmpty;

    public string Text => string.Join('\n', Section("undecided", Undecided)
        .Concat(Section("allowed by two entries", Ambiguous))
        .Concat(Section("unclassified member", Unclassified))
        .Concat(Section("not covered", Uncovered)));

    public static AllocationVerdict Of(ChainReading reading, ExceptionList exceptions)
    {
        var judged = reading.Sites
            .Select(found => (Found: found, Allowed: Allowing(exceptions, found)))
            .ToList();
        return new AllocationVerdict(
            Listed(judged.Where(s => !s.Found.Site.Unclassified && s.Allowed.Count == 0).Select(s => s.Found)),
            Listed(judged.Where(site => site.Allowed.Count > 1).Select(site => site.Found)),
            Listed(judged.Where(site => site.Found.Site.Unclassified).Select(site => site.Found)),
            reading.Uncovered,
            [
                .. judged
                    .SelectMany(site => site.Allowed.Select(entry => new EntryMatch(entry.Name, site.Found.Cell)))
                    .Distinct(),
            ]);
    }

    private static List<AllocationException> Allowing(ExceptionList exceptions, ChainSite found) =>
        [.. exceptions.Entries.Where(entry => entry.Allows(found.Cell, found.Site))];

    private static ImmutableArray<string> Listed(IEnumerable<ChainSite> sites) =>
    [
        .. sites
            .GroupBy(found => (found.Cell, found.Site.What, found.Site.How))
            .Select(group => Line([.. group]))
            .Order(StringComparer.Ordinal),
    ];

    private static string Line(IReadOnlyList<ChainSite> same)
    {
        var chains = same.Select(found => found.Chain).Distinct().Count();
        var first = same.OrderBy(found => found.Chain, StringComparer.Ordinal)
            .ThenBy(found => found.Site.Path, StringComparer.Ordinal)
            .First();
        var site = first.Site;
        return site.What.Instruction + " " + site.What.Subject + " | " + site.How.Text + " | " + first.Cell.Text
            + " | " + chains + " chains, first " + first.Chain + " | in " + site.Method + " | path " + site.Path;
    }

    private static IEnumerable<string> Section(string title, ImmutableArray<string> lines) =>
        lines.IsEmpty ? [] : lines.Select(line => "  " + line).Prepend(title + " (" + lines.Length + "):");
}
