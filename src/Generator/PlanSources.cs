using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace LinqLite.Generator;

internal static class PlanSources
{
    public static IEnumerable<PlanDocument> Group(EquatableArray<ChainPlan> plans)
    {
        var taken = new HashSet<string>(StringComparer.Ordinal);
        var ordered = plans
            .OrderBy(plan => plan.Terminal.Location.Data, StringComparer.Ordinal)
            .ThenBy(plan => plan.Terminal.Location.Display, StringComparer.Ordinal);
        var shapes = ordered
            .Select((plan, index) => (Plan: plan, Shared: Emitter.ShareKey(plan), Index: index))
            .GroupBy(site => site.Shared is null ? (site.Index, string.Empty) : (-1, site.Shared));
        foreach (var shape in shapes)
        {
            var sites = EquatableArray.From(shape.Select(site => site.Plan));
            var key = shape.First().Shared ?? sites[0].Terminal.Location.Data;
            yield return new PlanDocument(HintNames.For(key, taken), sites);
        }
    }

    public static EquatableArray<ChainPlan> Configured(EquatableArray<ChainPlan> plans, bool optimized) =>
        optimized ? plans : EquatableArray.From(plans.Select(plan => plan with { Optimized = false }));

    public static string Render(PlanDocument document) =>
        Emitter.Emit([.. document.Sites], HintNames.Scope(document.Hint)).Render();

    public static SourceDocument Attribute() => new(HintNames.Attribute, Emitter.SharedAttribute().Render());

    public static void Add(SourceProductionContext context, SourceDocument document) =>
        context.AddSource(document.Hint, SourceText.From(document.Text, Encoding.UTF8));
}
