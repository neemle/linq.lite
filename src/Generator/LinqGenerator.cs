using System;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Generator;

[Generator]
public sealed class LinqGenerator : IIncrementalGenerator
{
    private readonly Func<SemanticModel, InvocationExpressionSyntax, CancellationToken, ChainPlan?> _planner;

    private readonly Func<CsDocument, string?> _fault;

    public LinqGenerator()
        : this(ChainFinder.Find)
    {
    }

    internal LinqGenerator(
        Func<SemanticModel, InvocationExpressionSyntax, CancellationToken, ChainPlan?> planner,
        Func<CsDocument, string?>? fault = null)
    {
        _planner = planner;
        _fault = fault ?? ModelCheck.Fault;
    }

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var settings = GeneratorSettings.Of(context).WithTrackingName(TrackingNames.Settings);
        var active = settings
            .Select(static (settings, _) => settings.Active)
            .WithTrackingName(TrackingNames.Active);
        var candidates = context.SyntaxProvider
            .CreateSyntaxProvider(ChainFinder.IsCandidate,
                static (candidate, _) => (InvocationExpressionSyntax)candidate.Node)
            .Combine(active)
            .Where(static pair => pair.Right)
            .Select(static (pair, _) => pair.Left);
        var planned = candidates
            .Collect()
            .Combine(context.CompilationProvider)
            .SelectMany((pair, cancellationToken) =>
                ChainFinder.FindAll(pair.Right, pair.Left, _planner, cancellationToken));
        var plans = ChainFailures.Reported(context, planned)
            .WithTrackingName(TrackingNames.Plans)
            .Collect()
            .Select(static (all, _) => new EquatableArray<ChainPlan>(all))
            .WithTrackingName(TrackingNames.Collected);
        var rewriting = settings.Select(static (settings, _) => settings.Active && settings.QueryRewrite);
        var signing = settings
            .Combine(context.CompilationProvider)
            .Select(static (pair, _) => (Full: FullSigning.Of(pair.Right), pair.Left.Strict));
        var walked = candidates
            .Combine(rewriting)
            .Where(static pair => pair.Right && QuerySyntaxBelow.Of(pair.Left))
            .Select(static (pair, _) => pair.Left)
            .Collect()
            .Combine(context.CompilationProvider)
            .SelectMany(static (pair, cancellationToken) =>
                ChainFinder.FindAll(pair.Right, pair.Left, ChainFinder.FindQuery, cancellationToken));
        var taken = ChainFailures.Reported(context, walked)
            .Collect()
            .Select(static (all, _) => new EquatableArray<ChainPlan>(all))
            .Combine(signing);
        var refused = taken.Select(static (pair, _) =>
            (Said: pair.Right.Full && pair.Left.Length > 0, pair.Right.Strict));
        context.RegisterSourceOutput(refused, static (production, found) =>
        {
            if (found.Said)
            {
                SignedQueryWarning.Report(production, found.Strict);
            }
        });
        var queries = taken
            .Select(static (pair, _) => pair.Right.Full ? default : pair.Left)
            .WithTrackingName(TrackingNames.Queries);
        var merged = plans
            .Combine(queries)
            .Combine(active)
            .Select(static (pair, _) => pair.Right ? QueryPlans.Merged(pair.Left.Left, pair.Left.Right) : default)
            .WithTrackingName(TrackingNames.Merged);
        var optimized = context.CompilationProvider
            .Select(static (compilation, _) => compilation.Options.OptimizationLevel == OptimizationLevel.Release)
            .WithTrackingName(TrackingNames.Optimized);
        var core = settings.Select(static (settings, _) => settings.Core);
        var configured = merged
            .Combine(optimized.Combine(core))
            .Select(static (pair, _) => PlanSources.Configured(pair.Left, pair.Right.Left, pair.Right.Right))
            .WithTrackingName(TrackingNames.Configured);
        // Made here, so it lives as long as the pipeline of one driver: one project, from one edit to the next.
        var renderer = new DocumentRenderer(_fault);
        var sources = configured.SelectMany(renderer.Render).WithTrackingName(TrackingNames.Sources);
        context.RegisterSourceOutput(sources, PlanSources.Add);
        var doubled = context.CompilationProvider
            .Combine(active)
            .Select(static (pair, _) => pair.Right && FrameworkNameGuard.Doubled(pair.Left))
            .WithTrackingName(TrackingNames.Doubled);
        context.RegisterSourceOutput(doubled, PlanSources.Renew);
    }
}
