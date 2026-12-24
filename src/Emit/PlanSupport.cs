using System.Linq;

namespace LinqLite.Emit;

internal static class PlanSupport
{
    private const int Root = -1;

    public static FoldResult Evaluate(ChainPlan plan)
    {
        if (plan.Language != LanguageForm.Current && !HasOlderForm(plan))
        {
            return FoldResult.Refuse(RefusalReason.LanguageVersionNotSupported, Root);
        }

        if (RootRefusal(plan) is { } refused)
        {
            return refused;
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

    // An element the generator cannot write, or a generated root whose call cannot be taken.
    private static FoldResult? RootRefusal(ChainPlan plan)
    {
        if (!TypeText.IsUnderstood(plan.ElementType))
        {
            return FoldResult.Refuse(RefusalReason.RootElementNotSupported, Root);
        }

        return RootTraits.Generated(plan.Root) && plan.RootLocation is null
            ? FoldResult.Refuse(RefusalReason.LocationNotInterceptable, Root)
            : null;
    }

    // The link a generic site refuses, or an operand of another collection type behind a link.
    private static int? OpenLink(ChainPlan plan)
    {
        if (plan.TypeParameters.Length == 0)
        {
            return CollectionLinks.OpenOperand(plan);
        }

        return UnitTable.OpenLink(plan.Root, plan.Stages) ?? CollectionLinks.OpenOperand(plan)
            ?? (plan.Terminal.Viewed ? plan.Stages.Length : null);
    }

    // Before C# 11: an array or a list with the links and operands whose code is compiled at every older version.
    private static bool HasOlderForm(ChainPlan plan) =>
        plan.Root is RootKind.Array or RootKind.List
        && plan.TypeParameters.All(parameter => !parameter.Carried)
        && plan.Stages.All(stage =>
            stage.ArgumentKind != ArgumentKind.Range && stage.OperandRoot != RootKind.Collection
            && !(stage.OperandRoot is { } operand && RootTraits.Generated(operand)));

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
        UnitTable.Fold(root, plan.Stages, plan.Terminal);

    private static int? UnderstoodFailingLink(ChainPlan plan)
    {
        for (var index = 0; index < plan.Stages.Length; index++)
        {
            var stage = plan.Stages[index];
            string[] texts = [stage.ArgumentType, stage.ResultElementType, stage.Consumed ?? stage.ResultElementType];
            if (!texts.All(TypeText.IsUnderstood))
            {
                return index;
            }
        }

        if (!TypeText.IsUnderstood(plan.Terminal.ResultType)
            || !TypeText.IsUnderstood(plan.Terminal.SourceElement ?? plan.Terminal.ResultType)
            || !ArgumentsUnderstood(plan))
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
}
