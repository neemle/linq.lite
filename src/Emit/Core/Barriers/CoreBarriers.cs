using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The links that end a segment, each family's in its own file of this class. There is none yet.
internal static partial class CoreBarriers
{
    private static readonly Dictionary<OperatorKind, IBarrier> Known = Registered();

    public static bool Has(OperatorKind kind) => Known.ContainsKey(kind);

    public static IBarrier Of(OperatorKind kind) => Known[kind];

    static partial void Ordering(List<IBarrier> roles);

    static partial void Grouping(List<IBarrier> roles);

    static partial void Joins(List<IBarrier> roles);

    private static Dictionary<OperatorKind, IBarrier> Registered()
    {
        List<IBarrier> roles = [];
        Ordering(roles);
        Grouping(roles);
        Joins(roles);
        return roles.ToDictionary(barrier => barrier.Operator);
    }
}
