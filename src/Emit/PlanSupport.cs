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

        if (OpenLink(plan) is { } open)
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, open);
        }

        var fold = Folded(plan);
        if (!fold.Accepted)
        {
            return fold;
        }

        if (SteppedRange(plan) is { } range)
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, range);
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

    // The link a generic site refuses, or an operand of another collection type behind a link.
    private static int? OpenLink(ChainPlan plan) => plan.TypeParameters.Length == 0
        ? CollectionLinks.OpenOperand(plan)
        : UnitTable.OpenLink(plan.Root, plan.Stages) ?? CollectionLinks.OpenOperand(plan)
            ?? CollectionLinks.OpenPart(plan) ?? (EndsOpen(plan) ? plan.Stages.Length : null);

    // Behind an index form of a generic site an added item or operand answers Count, Sum and ToList.
    private static bool EndsOpen(ChainPlan plan) => plan.Stages.Length > 1
        && plan.Stages[^1].ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence
        && !EmissionWalks.Answered(plan.Terminal.Kind);

    // A stepped carrier keeps its counts in two bounds that move; a Take(Range) has no such form.
    private static int? SteppedRange(ChainPlan plan)
    {
        var range = plan.Stages.Select((stage, index) => (stage, index))
            .FirstOrDefault(pair => pair.stage.ArgumentKind == ArgumentKind.Range, (null!, -1)).index;
        return range >= 0 && GenericLayout.Steps(plan) ? range : null;
    }

    private static FoldResult Folded(ChainPlan plan)
    {
        if (plan.Collection is not { } collection)
        {
            return Folded(plan, plan.Root);
        }

        if (!collection.IsUnderstood(plan.ElementType))
        {
            return FoldResult.Refuse(RefusalReason.TypeTextNotSupported, Root);
        }

        if (plan.Stages.Length == 0 && !BareTerminal.Answers(plan))
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, 0);
        }

        var links = plan.Stages.Select(stage => stage.Operator).ToList();
        if (plan.Opening?.FailingLink(links, plan.Terminal.Kind) is { } asked)
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, asked);
        }

        var listed = collection.IsExact ? null : Folded(plan, RootKind.Listed);
        return listed is { Accepted: false } ? listed : Folded(plan, plan.Root);
    }

    private static FoldResult Folded(ChainPlan plan, RootKind root) =>
        UnitTable.Fold(root, plan.Stages.Select(stage => stage.Operator), plan.Terminal.Kind);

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
