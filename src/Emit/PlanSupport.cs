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

        if (RootTraits.Generated(plan.Root) && plan.RootLocation is null)
        {
            return FoldResult.Refuse(RefusalReason.LocationNotInterceptable, Root);
        }

        if (plan.TypeParameters.Length > 0 && UnitTable.OpenLink(plan.Root, plan.Stages) is { } open)
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, open);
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

        if (GenericLayout.HidesACarriedType(plan))
        {
            return FoldResult.Refuse(RefusalReason.TypeNotNameable, Root);
        }

        if (!IsEmitted(fold.State!, plan))
        {
            return FoldResult.Refuse(RefusalReason.TerminalNotEmitted, plan.Stages.Length);
        }

        return fold;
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

        if (!TypeText.IsUnderstood(plan.Terminal.ResultType) || !ArgumentsUnderstood(plan))
        {
            return plan.Stages.Length;
        }

        return null;
    }

    private static bool IsEmitted(UnitState state, ChainPlan plan) =>
        state.Answer(plan.Terminal.Kind) is { } emission && EmissionRequirements.Met(emission, plan)
        && !(state.IsWrapper && plan.TypeParameters.Length > 0
            && plan.Terminal.Kind is not (TerminalKind.Count or TerminalKind.Sum or TerminalKind.ToList));

    private static bool ArgumentsUnderstood(ChainPlan plan) =>
        plan.Terminal.Arguments.All(argument => TypeText.IsUnderstood(argument.TypeText));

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
}
