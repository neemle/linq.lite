using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The links the new core writes; each family adds its stages in its own file of this class.
internal static partial class CoreStages
{
    private static readonly Dictionary<OperatorKind, IStage> Known = Registered();

    public static bool Has(OperatorKind kind) => Known.ContainsKey(kind);

    public static IStage Of(OperatorKind kind) => Known[kind];

    static partial void Windows(List<IStage> roles);

    static partial void Indexed(List<IStage> roles);

    static partial void Sets(List<IStage> roles);

    static partial void Flattening(List<IStage> roles);

    static partial void Joins(List<IStage> roles);

    private static Dictionary<OperatorKind, IStage> Registered()
    {
        List<IStage> roles = [new WhereStage(), new SelectStage()];
        Windows(roles);
        Indexed(roles);
        Sets(roles);
        Flattening(roles);
        Joins(roles);
        return roles.ToDictionary(stage => stage.Operator);
    }
}
