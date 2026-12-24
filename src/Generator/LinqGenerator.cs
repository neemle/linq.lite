using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

[Generator]
public sealed class LinqGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var plans = context.SyntaxProvider
            .CreateSyntaxProvider(ChainFinder.IsCandidate, ChainFinder.Find)
            .WithTrackingName(TrackingNames.Plans)
            .Where(static plan => plan is not null)
            .Select(static (plan, _) => plan!)
            .Collect()
            .Select(static (all, _) => new EquatableArray<ChainPlan>(all))
            .WithTrackingName(TrackingNames.Collected);
        var queries = context.SyntaxProvider
            .CreateSyntaxProvider(ChainFinder.IsQueryCandidate, ChainFinder.FindQuery)
            .Where(static plan => plan is not null)
            .Select(static (plan, _) => plan!)
            .Collect()
            .Select(static (all, _) => new EquatableArray<ChainPlan>(all))
            .WithTrackingName(TrackingNames.Queries);
        var settings = context.AnalyzerConfigOptionsProvider.Select(GeneratorSettings.From)
            .WithTrackingName(TrackingNames.Settings);
        var active = plans
            .Combine(queries)
            .Combine(settings)
            .Select(static (pair, _) => pair.Right.Active
                ? QueryPlans.Merged(pair.Left.Left, pair.Left.Right, pair.Right.QueryRewrite)
                : default)
            .WithTrackingName(TrackingNames.Active);
        var optimized = context.CompilationProvider
            .Select(static (compilation, _) => compilation.Options.OptimizationLevel == OptimizationLevel.Release)
            .WithTrackingName(TrackingNames.Optimized);
        var configured = active
            .Combine(optimized)
            .Select(static (pair, _) => PlanSources.Configured(pair.Left, pair.Right))
            .WithTrackingName(TrackingNames.Configured);
        // Made here, so it lives as long as the pipeline of one driver: one project, from one edit to the next.
        var renderer = new DocumentRenderer();
        var sources = configured.SelectMany(renderer.Render).WithTrackingName(TrackingNames.Sources);
        context.RegisterSourceOutput(sources, PlanSources.Add);
        var doubled = context.CompilationProvider
            .Select(static (compilation, _) => FrameworkNameGuard.Doubled(compilation))
            .WithTrackingName(TrackingNames.Doubled);
        context.RegisterSourceOutput(doubled, PlanSources.Renew);
    }
}
