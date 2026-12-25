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
        var settings = context.AnalyzerConfigOptionsProvider.Select(GeneratorSettings.From);
        var readable = context.CompilationProvider.Select(ReportSeverities.Enabled);
        var signs = context.CompilationProvider.Select(static (compilation, _) => KeyContainer.Signs(compilation));
        var active = settings
            .Combine(signs)
            .Select(static (pair, _) => KeyContainer.Applied(pair.Left, pair.Right))
            .Combine(readable)
            .Select(static (pair, _) => (Read: pair.Left.Active && pair.Right, Queries: pair.Left.QueryRewrite))
            .WithTrackingName(ReportTrackingNames.Active);
        var entries = context.CompilationProvider
            .Combine(active)
            .SelectMany(static (pair, cancellationToken) =>
                pair.Right.Read ? ReportFinder.FindAll(pair.Left, pair.Right.Queries, cancellationToken) : [])
            .WithTrackingName(ReportTrackingNames.Entries)
            .Collect()
            .Select(static (all, _) => new EquatableArray<ChainReportEntry>(all))
            .WithTrackingName(ReportTrackingNames.Collected);
        context.RegisterSourceOutput(entries, Report);
        TargetStandDown.Register(context, settings);
        ChainLimitWarning.Register(context);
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
        foreach (var entry in ordered.Where(entry => entry.Severity != ReportDiagnostic.Suppress))
        {
            context.ReportDiagnostic(ReportDiagnostics.ForChain(entry));
        }

        var summary = ReportSeverities.OfAll(ordered.Select(entry => entry.SummarySeverity).ToList());
        if (summary != ReportDiagnostic.Suppress)
        {
            context.ReportDiagnostic(ReportDiagnostics.ForSummary([.. ordered], summary));
        }
    }
}
