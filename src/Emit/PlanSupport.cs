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

    private static bool IsEmitted(UnitState state, ChainPlan plan) => state.Answer(plan.Terminal.Kind) switch
    {
        TerminalEmission.FusedCount => true,
        TerminalEmission.FusedSum => IsInt(plan.Terminal.ResultType) && IsInt(LastElement(plan)),
        TerminalEmission.FusedToList => true,
        TerminalEmission.FusedCountPredicate =>
            HasPredicate(plan) && IsInt(plan.Terminal.ResultType) && !IsGeneric(plan),
        TerminalEmission.FusedAnyPredicate or TerminalEmission.FusedAllPredicate =>
            HasPredicate(plan) && IsBool(plan.Terminal.ResultType) && !IsGeneric(plan),
        _ => false,
    };

    private static bool ArgumentsUnderstood(ChainPlan plan) =>
        plan.Terminal.Arguments.All(argument => TypeText.IsUnderstood(argument.TypeText));

    private static bool IsGeneric(ChainPlan plan) => plan.TypeParameters.Length > 0;

    private static bool HasPredicate(ChainPlan plan) => plan.Terminal.Arguments.Length == 1;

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

    private static bool IsBool(string type) => type is "bool" or "global::System.Boolean";

    private static bool IsInt(string type) => type is "int" or "global::System.Int32";
}
