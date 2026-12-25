using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The links that end a segment; a barrier added here is where the planner cuts. There is none yet.
internal static class CoreBarriers
{
    private static readonly Dictionary<OperatorKind, IBarrier> Known =
        Array.Empty<IBarrier>().ToDictionary(barrier => barrier.Operator);

    public static bool Has(OperatorKind kind) => Known.ContainsKey(kind);

    public static IBarrier Of(OperatorKind kind) => Known[kind];
}
