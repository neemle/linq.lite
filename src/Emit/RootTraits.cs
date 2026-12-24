using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

public static class RootTraits
{
    public static IReadOnlyList<RootKind> Collections { get; } = [RootKind.Array, RootKind.List];

    public static IReadOnlyList<RootKind> Generators { get; } = [RootKind.Range, RootKind.Repeat];

    internal static bool Narrows(ChainPlan plan, int stage) => Generated(plan.Root)
        && plan.Stages[stage].ArgumentKind == ArgumentKind.Count
        && !plan.Stages.Take(stage).Any(earlier => OperatorTraits.Filters(earlier.Operator));

    public static bool Generated(RootKind root) => root is RootKind.Range or RootKind.Repeat;
}
