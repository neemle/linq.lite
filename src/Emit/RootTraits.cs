using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

public static class RootTraits
{
    public static IReadOnlyList<RootKind> Generators { get; } = [RootKind.Range, RootKind.Repeat];

    // System.Linq moves the bounds only while its sequence stays a partition: behind Select and Skip or Take alone.
    internal static bool Narrows(ChainPlan plan, int stage) => Generated(plan.Root)
        && plan.Stages[stage].ArgumentKind == ArgumentKind.Count
        && !plan.Stages[stage].Viewed
        && plan.Stages.Take(stage).All(Partitioned);

    private static bool Partitioned(Stage earlier) => !earlier.Viewed
        && (earlier.ArgumentKind == ArgumentKind.Count || earlier.Operator == OperatorKind.Select);

    public static bool Generated(RootKind root) => root is RootKind.Range or RootKind.Repeat;
}
