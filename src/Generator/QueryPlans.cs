using System.Collections.Generic;
using System.Linq;
using LinqLite.Emit;

namespace LinqLite.Generator;

// With the patch step the walked plan of a chain replaces the plan that reads its query as one opaque sequence.
internal static class QueryPlans
{
    public static EquatableArray<ChainPlan> Merged(
        EquatableArray<ChainPlan> plans,
        EquatableArray<ChainPlan> queries,
        bool rewrite)
    {
        if (!rewrite || queries.Length == 0)
        {
            return plans;
        }

        var walked = new HashSet<string>(queries.Select(plan => plan.Terminal.Location.Data));
        return EquatableArray.From(plans.Where(plan => !walked.Contains(plan.Terminal.Location.Data)).Concat(queries));
    }
}
