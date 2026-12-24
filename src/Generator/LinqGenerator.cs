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
        var settings = context.AnalyzerConfigOptionsProvider.Select(GeneratorSettings.From)
            .WithTrackingName(TrackingNames.Settings);
        var active = plans
            .Combine(settings)
            .Select(static (pair, _) => pair.Right.Active ? pair.Left : default)
            .WithTrackingName(TrackingNames.Active);
        // Made here, so it lives as long as the pipeline of one driver: one project, from one edit to the next.
        var renderer = new DocumentRenderer();
        var sources = active.SelectMany(renderer.Render).WithTrackingName(TrackingNames.Sources);
        context.RegisterSourceOutput(sources, PlanSources.Add);
    }
}
