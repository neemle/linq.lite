using System;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

[Generator]
public sealed class ChainReportGenerator : IIncrementalGenerator
{
    private readonly Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> _planner;

    public ChainReportGenerator()
        : this(PlanBuilder.Attempt)
    {
    }

    internal ChainReportGenerator(Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner) =>
        _planner = planner;

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var planner = _planner;
        var settings = GeneratorSettings.Of(context);
        var readable = context.CompilationProvider.Select(ReportSeverities.Enabled);
        var active = settings
            .Combine(context.CompilationProvider)
            .Select(static (pair, _) => KeyContainer.Applied(pair.Left, pair.Right))
            .Combine(readable)
            .Select(static (pair, _) => (Read: pair.Left.Active && pair.Right, Queries: pair.Left.QueryRewrite))
            .WithTrackingName(ReportTrackingNames.Active);
        var entries = context.CompilationProvider
            .Combine(active)
            .SelectMany((pair, cancellationToken) => pair.Right.Read
                ? ReportFinder.FindAll(pair.Left, pair.Right.Queries, planner, cancellationToken)
                : [])
            .WithTrackingName(ReportTrackingNames.Entries)
            .Collect()
            .Select(static (all, _) => new EquatableArray<ChainReportEntry>(all))
            .WithTrackingName(ReportTrackingNames.Collected);
        context.RegisterSourceOutput(entries, Report);
        TargetStandDown.Register(context, settings);
        ChainLimitWarning.Register(context, planner);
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
