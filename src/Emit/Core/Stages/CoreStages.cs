using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The links the new core writes; a stage added here is admitted by the planner.
internal static class CoreStages
{
    private static readonly Dictionary<OperatorKind, IStage> Known =
        new IStage[] { new WhereStage(), new SelectStage() }.ToDictionary(stage => stage.Operator);

    public static bool Has(OperatorKind kind) => Known.ContainsKey(kind);

    public static IStage Of(OperatorKind kind) => Known[kind];
}
