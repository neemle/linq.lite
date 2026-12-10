// Reads the interception report from the diagnostics of a harness run, the way an audit or an oracle would.
using System.Collections.Immutable;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;

namespace LinqLite.Integration.Tests;

internal sealed record ReportItem(string Id, string Outcome, string Reason, string Link, string Chain, int Start);

internal static class ReportReader
{
    public static ImmutableArray<ReportItem> Chains(ImmutableArray<Diagnostic> report) =>
        [.. report.Where(d => d.Id != ReportDescriptors.SummaryId).Select(Item).OrderBy(item => item.Start)];

    public static ImmutableDictionary<string, string?> Summary(ImmutableArray<Diagnostic> report) =>
        report.Single(d => d.Id == ReportDescriptors.SummaryId).Properties;

    public static ReportItem Item(Diagnostic diagnostic) => new(
        diagnostic.Id,
        diagnostic.Properties[ReportDescriptors.OutcomeProperty]!,
        diagnostic.Properties.GetValueOrDefault(ReportDescriptors.ReasonProperty) ?? string.Empty,
        diagnostic.Properties.GetValueOrDefault(ReportDescriptors.LinkProperty) ?? string.Empty,
        diagnostic.Properties[ReportDescriptors.ChainProperty]!,
        diagnostic.Location.SourceSpan.Start);
}
