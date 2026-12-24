using System.Linq;

namespace LinqLite.Emit;

// One element type under two spellings, which differ in annotations or tuple names: the flow analysis alone objects.
internal static class RespelledElements
{
    private const string List = "global::System.Collections.Generic.List<";

    public static bool In(ChainPlan plan) => plan.TypeParameters.Length == 0
        && (Terminal(plan) || Enumerable.Range(0, plan.Stages.Length).Any(link => Link(plan, link)));

    private static bool Terminal(ChainPlan plan) =>
        plan.Terminal.SourceElement is { } read && read != Made(plan, plan.Stages.Length);

    private static bool Link(ChainPlan plan, int link)
    {
        var stage = plan.Stages[link];
        return stage.Consumed is not null
            || (stage.OperandRoot is { } root and not RootKind.Collection
                && stage.ArgumentType != Operand(root, Made(plan, link)));
    }

    private static string Operand(RootKind root, string element) =>
        root == RootKind.List ? List + element + ">" : element + "[]";

    private static string Made(ChainPlan plan, int position) =>
        position == 0 ? plan.ElementType : plan.Stages[position - 1].ResultElementType;
}
