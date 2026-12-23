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
    public static void Add(SourceProductionContext context, EquatableArray<ChainPlan> plans)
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
            var sites = shape.Select(site => site.Plan).ToArray();
            var key = shape.First().Shared ?? sites[0].Terminal.Location.Data;
            var hint = HintNames.For(key, taken);
            var text = Emitter.Emit(sites, HintNames.Scope(hint)).Render();
            context.AddSource(hint, SourceText.From(text, Encoding.UTF8));
        }
    }
}
