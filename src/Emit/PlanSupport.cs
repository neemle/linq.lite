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

        if (!TypeText.IsUnderstood(plan.ElementType))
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

        return Chosen(plan, fold);
    }

    // Chosen at run time, the chain over an array and over a list has to be emitted as well.
    private static FoldResult Chosen(ChainPlan plan, FoldResult fold) =>
        RunTimeRoot.Sorts(plan) && !HasSortedBodies(plan)
            ? FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, 0)
            : fold;

    private static bool HasSortedBodies(ChainPlan plan) => plan.TypeParameters.Length == 0 && !plan.Views
        && plan.Stages.All(stage => stage.Operator is OperatorKind.Select or OperatorKind.Where)
        && Evaluate(plan with { Root = RootKind.Array, Collection = null }).Accepted
        && Evaluate(plan with { Root = RootKind.List, Collection = null }).Accepted;

    // The link a generic site refuses, or an operand of another collection type behind a link.
    private static int? OpenLink(ChainPlan plan) => plan.TypeParameters.Length == 0
        ? CollectionLinks.OpenOperand(plan)
        : UnitTable.OpenLink(plan.Root, plan.Stages) ?? CollectionLinks.OpenOperand(plan)
            ?? CollectionLinks.OpenPart(plan)
            ?? (plan.Terminal.Viewed || EndsOpen(plan) ? plan.Stages.Length : null);

    private static bool EndsOpen(ChainPlan plan) => plan.Stages.Length > 1
        && plan.Stages[^1].ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence
        && !EmissionWalks.Answered(plan.Terminal.Kind);

    private static int? SteppedRange(ChainPlan plan)
    {
        var range = plan.Stages.Select((stage, index) => (stage, index))
            .FirstOrDefault(pair => pair.stage.ArgumentKind == ArgumentKind.Range, (null!, -1)).index;
        return range >= 0 && GenericLayout.Steps(plan) ? range : null;
    }

    private static bool HasOlderForm(ChainPlan plan) =>
        plan.Root is RootKind.Array or RootKind.List
        && plan.TypeParameters.All(parameter => !parameter.Carried)
        && !ChainParts.Of(plan).Skip(1).Any()
        && !MixesIndexes(plan)
        && plan.Stages.All(stage =>
            stage.ArgumentKind != ArgumentKind.Range && stage.OperandRoot != RootKind.Collection);

    private static bool MixesIndexes(ChainPlan plan) =>
        plan.Stages.Any(stage => OperatorTraits.Indexed(stage.Operator))
        && plan.Stages.Any(stage => stage.ArgumentKind != ArgumentKind.Delegate);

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
        state.Answer(plan.Terminal.Kind) is { } emission
        && (IsOwn(plan) || EmissionRequirements.Met(emission, plan))
        && !NamesAGenericPart(state, plan)
        && !SearchesAnIterator(state, plan);

    private static bool NamesAGenericPart(UnitState state, ChainPlan plan) =>
        state.IsWrapper && !state.OverACollection && plan.TypeParameters.Length > 0
        && !EmissionWalks.Answered(plan.Terminal.Kind);

    private static bool IsOwn(ChainPlan plan) => plan.Stages.Length == 0 && OwnTerminal.Answers(plan);

    // Last and Any search the operand before the answer is known, and an operand that is an iterator searches itself.
    private static bool SearchesAnIterator(UnitState state, ChainPlan plan) =>
        state is { Kind: UnitKind.Concat2, OverACollection: true }
        && plan.Terminal.Kind is TerminalKind.Any or TerminalKind.Last or TerminalKind.LastOrDefault
        && !Wrapping.OperandSearchable(plan);

    private static bool ArgumentsUnderstood(ChainPlan plan) =>
        plan.Terminal.Arguments.All(argument => TypeText.IsUnderstood(argument.TypeText));
}
