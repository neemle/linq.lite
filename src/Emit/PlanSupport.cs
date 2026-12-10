using System;
using System.Linq;

namespace LinqLite.Emit;

internal static class PlanSupport
{
    public static void Check(ChainPlan plan)
    {
        var fold = UnitTable.Fold(plan.Root, plan.Stages.Select(s => s.Operator), plan.Terminal.Kind);
        if (!fold.Accepted)
        {
            throw new ArgumentException("The plan is refused: " + fold.Refusal + " at link " + fold.FailingLink + ".", nameof(plan));
        }

        switch (fold.State!.Answer(plan.Terminal.Kind))
        {
            case TerminalEmission.FusedCount:
                break;
            case TerminalEmission.FusedSum when IsInt(plan.Terminal.ResultType) && IsInt(LastElement(plan)):
                break;
            default:
                throw new NotSupportedException("The terminal " + plan.Terminal.Kind + " over " + LastElement(plan) + " is not emitted yet.");
        }

        if (plan.TypeParameters.Length > 0 && !IsSingleParameterWhereCount(plan))
        {
            throw new NotSupportedException("A generic plan is emitted only for Where stages over one type parameter and Count.");
        }
    }

    private static string LastElement(ChainPlan plan) => plan.Stages.Length == 0 ? plan.ElementType : plan.Stages[^1].ResultElementType;

    private static bool IsInt(string type) => type is "int" or "global::System.Int32";

    private static bool IsSingleParameterWhereCount(ChainPlan plan) =>
        plan.TypeParameters.Length == 1
        && plan.ElementType == plan.TypeParameters[0].Name
        && plan.Terminal.Kind == TerminalKind.Count
        && plan.Stages.All(s => s.Operator == OperatorKind.Where);
}
