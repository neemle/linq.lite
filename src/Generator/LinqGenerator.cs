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
        context.RegisterSourceOutput(plans, PlanSources.Add);
    }
}
