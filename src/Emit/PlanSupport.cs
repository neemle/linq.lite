using System.Linq;

namespace LinqLite.Emit;

internal static class PlanSupport
{
    private const int Root = -1;

    public static FoldResult Evaluate(ChainPlan plan)
    {
        if (!CanCarry(plan.ElementType))
        {
            return FoldResult.Refuse(RefusalReason.RootElementNotSupported, Root);
        }

        var fold = UnitTable.Fold(plan.Root, plan.Stages.Select(s => s.Operator), plan.Terminal.Kind);
        if (!fold.Accepted)
        {
            return fold;
        }

        var text = UnderstoodFailingLink(plan);
        if (text is not null)
        {
            return FoldResult.Refuse(RefusalReason.TypeTextNotSupported, text.Value);
        }

        if (!IsEmitted(fold.State!, plan))
        {
            return FoldResult.Refuse(RefusalReason.TerminalNotEmitted, plan.Stages.Length);
        }

        var generic = GenericFailingLink(plan);
        return generic is null ? fold : FoldResult.Refuse(RefusalReason.GenericPlanNotEmitted, generic.Value);
    }

    private static int? UnderstoodFailingLink(ChainPlan plan)
    {
        for (var index = 0; index < plan.Stages.Length; index++)
        {
            var stage = plan.Stages[index];
            if (!TypeText.IsUnderstood(stage.ArgumentType) || !TypeText.IsUnderstood(stage.ResultElementType))
            {
                return index;
            }
        }

        if (!TypeText.IsUnderstood(plan.Terminal.ResultType))
        {
            return plan.Stages.Length;
        }

        return plan.TypeParameters.SelectMany(p => p.Constraints).All(ConstraintText.IsUnderstood) ? null : Root;
    }

    private static bool IsEmitted(UnitState state, ChainPlan plan) => state.Answer(plan.Terminal.Kind) switch
    {
        TerminalEmission.FusedCount => true,
        TerminalEmission.FusedSum => IsInt(plan.Terminal.ResultType) && IsInt(LastElement(plan)),
        TerminalEmission.FusedToList => true,
        _ => false,
    };

    private static int? GenericFailingLink(ChainPlan plan)
    {
        if (plan.TypeParameters.Length == 0)
        {
            return null;
        }

        var firstOther = plan.Stages.Select((stage, index) => (stage, index)).FirstOrDefault(pair => pair.stage.Operator != OperatorKind.Where);
        if (firstOther.stage is not null)
        {
            return firstOther.index;
        }

        return plan.TypeParameters.Length == 1 && plan.ElementType == plan.TypeParameters[0].Name && plan.Terminal.Kind == TerminalKind.Count
            ? null
            : Root;
    }

    private static bool CanCarry(string elementType) =>
        TypeText.IsUnderstood(elementType) && !elementType.Contains('(') && !HasMultiDimensionalArray(elementType);

    private static bool HasMultiDimensionalArray(string text)
    {
        var inBrackets = false;
        foreach (var c in text)
        {
            switch (c)
            {
                case '[':
                    inBrackets = true;
                    break;
                case ']':
                    inBrackets = false;
                    break;
                case ',' when inBrackets:
                    return true;
            }
        }

        return false;
    }

    private static string LastElement(ChainPlan plan) => plan.Stages.Length == 0 ? plan.ElementType : plan.Stages[^1].ResultElementType;

    private static bool IsInt(string type) => type is "int" or "global::System.Int32";
}
