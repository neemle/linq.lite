using System;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

[Generator]
public sealed class ChainReportGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var entries = context.SyntaxProvider
            .CreateSyntaxProvider(ReportFinder.IsCandidate, ReportFinder.Find)
            .WithTrackingName(ReportTrackingNames.Entries)
            .Where(static entry => entry is not null)
            .Select(static (entry, _) => entry!)
            .Collect()
            .Select(static (all, _) => new EquatableArray<ChainReportEntry>(all))
            .WithTrackingName(ReportTrackingNames.Collected);
        var settings = context.AnalyzerConfigOptionsProvider.Select(GeneratorSettings.From);
        var active = entries
            .Combine(settings)
            .Select(static (pair, _) => pair.Right.Active ? pair.Left : default)
            .WithTrackingName(ReportTrackingNames.Active);
        context.RegisterSourceOutput(active, Report);
    }

    private static void Report(SourceProductionContext context, EquatableArray<ChainReportEntry> entries)
    {
        if (entries.Length == 0)
        {
            return;
        }

        var ordered = entries
            .OrderBy(entry => entry.Place.Path, StringComparer.Ordinal)
            .ThenBy(entry => entry.Place.Span.Start)
            .ThenBy(entry => entry.Place.Span.Length)
            .ToList();
        foreach (var entry in ordered)
        {
            context.ReportDiagnostic(ReportDiagnostics.ForChain(entry));
        }

        context.ReportDiagnostic(ReportDiagnostics.ForSummary([.. ordered]));
    }
}
