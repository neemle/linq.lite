using System;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

[Generator]
public sealed class LinqGenerator : IIncrementalGenerator
{
    private readonly Func<SemanticModel, InvocationExpressionSyntax, CancellationToken, ChainPlan?> _planner;

    public LinqGenerator()
        : this(ChainFinder.Find)
    {
    }

    internal LinqGenerator(Func<SemanticModel, InvocationExpressionSyntax, CancellationToken, ChainPlan?> planner) =>
        _planner = planner;

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var settings = context.AnalyzerConfigOptionsProvider.Select(GeneratorSettings.From)
            .WithTrackingName(TrackingNames.Settings);
        var active = settings
            .Select(static (settings, _) => settings.Active)
            .WithTrackingName(TrackingNames.Active);
        var planned = context.SyntaxProvider
            .CreateSyntaxProvider(ChainFinder.IsCandidate,
                static (candidate, _) => (InvocationExpressionSyntax)candidate.Node)
            .Combine(active)
            .Where(static pair => pair.Right)
            .Select(static (pair, _) => pair.Left)
            .Collect()
            .Combine(context.CompilationProvider)
            .SelectMany((pair, cancellationToken) =>
                ChainFinder.FindAll(pair.Right, pair.Left, _planner, cancellationToken));
        var plans = ChainFailures.Reported(context, planned)
            .WithTrackingName(TrackingNames.Plans)
            .Collect()
            .Select(static (all, _) => new EquatableArray<ChainPlan>(all))
            .WithTrackingName(TrackingNames.Collected);
        var walked = context.SyntaxProvider
            .CreateSyntaxProvider(ChainFinder.IsQueryCandidate,
                static (candidate, _) => (InvocationExpressionSyntax)candidate.Node)
            .Combine(active)
            .Where(static pair => pair.Right)
            .Select(static (pair, _) => pair.Left)
            .Collect()
            .Combine(context.CompilationProvider)
            .SelectMany(static (pair, cancellationToken) =>
                ChainFinder.FindAll(pair.Right, pair.Left, ChainFinder.FindQuery, cancellationToken));
        var queries = ChainFailures.Reported(context, walked)
            .Collect()
            .Select(static (all, _) => new EquatableArray<ChainPlan>(all))
            .WithTrackingName(TrackingNames.Queries);
        var signs = context.CompilationProvider.Select(static (compilation, _) => KeyContainer.Signs(compilation));
        var rewriting = settings.Combine(signs)
            .Select(static (pair, _) => KeyContainer.Applied(pair.Left, pair.Right));
        var merged = plans
            .Combine(queries)
            .Combine(rewriting)
            .Select(static (pair, _) => pair.Right.Active
                ? QueryPlans.Merged(pair.Left.Left, pair.Left.Right, pair.Right.QueryRewrite)
                : default)
            .WithTrackingName(TrackingNames.Merged);
        var optimized = context.CompilationProvider
            .Select(static (compilation, _) => compilation.Options.OptimizationLevel == OptimizationLevel.Release)
            .WithTrackingName(TrackingNames.Optimized);
        var configured = merged
            .Combine(optimized)
            .Select(static (pair, _) => PlanSources.Configured(pair.Left, pair.Right))
            .WithTrackingName(TrackingNames.Configured);
        // Made here, so it lives as long as the pipeline of one driver: one project, from one edit to the next.
        var renderer = new DocumentRenderer();
        var sources = configured.SelectMany(renderer.Render).WithTrackingName(TrackingNames.Sources);
        context.RegisterSourceOutput(sources, PlanSources.Add);
        var doubled = context.CompilationProvider
            .Combine(active)
            .Select(static (pair, _) => pair.Right && FrameworkNameGuard.Doubled(pair.Left))
            .WithTrackingName(TrackingNames.Doubled);
        context.RegisterSourceOutput(doubled, PlanSources.Renew);
    }
}
