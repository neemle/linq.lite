using LinqLite.Emit;

namespace LinqLite.Generator;

internal sealed record PlanAttempt(ChainPlan? Plan, RefusalReason? Reason, string Link)
{
    public static PlanAttempt Accept(ChainPlan plan) => new(plan, null, string.Empty);

    public static PlanAttempt Refuse(RefusalReason reason, string link) => new(null, reason, link);
}
