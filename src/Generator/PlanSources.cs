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
        foreach (var plan in ordered)
        {
            var text = Emitter.Emit(plan).Render();
            context.AddSource(HintNames.For(plan.Terminal.Location.Data, taken), SourceText.From(text, Encoding.UTF8));
        }
    }
}
