using System.Linq;

namespace LinqLite.Emit;

// Which plans are emitted: run-time roots, counts from the end; Reverse and added values only where walked.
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

        if (OpenFromEnd(plan) is { } counted)
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, counted);
        }

        var fold = Followed(plan, Folded(plan));
        if (!fold.Accepted)
        {
            return fold;
        }

        if (Bodiless(plan) is { } link)
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, link);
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

    private static FoldResult Chosen(ChainPlan plan, FoldResult fold) =>
        RunTimeRoot.Sorts(plan) && !HasSortedBodies(plan)
            ? FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, 0)
            : fold;

    private static bool HasSortedBodies(ChainPlan plan) => plan.TypeParameters.Length == 0 && !plan.Views
        && plan.Stages.All(stage => stage.Operator is OperatorKind.Select or OperatorKind.Where)
        && Evaluate(plan with { Root = RootKind.Array, Collection = null }).Accepted
        && Evaluate(plan with { Root = RootKind.List, Collection = null }).Accepted;

    private static int? OpenLink(ChainPlan plan) => plan.TypeParameters.Length == 0
        ? GroupedLinks.Widened(plan) ?? CollectionLinks.OpenOperand(plan)
        : UnitTable.OpenLink(plan.Root, plan.Stages) ?? CollectionLinks.OpenOperand(plan)
            ?? CollectionLinks.OpenPart(plan)
            ?? (plan.Terminal.Viewed ? plan.Stages.Length : null);

    private static FoldResult Followed(ChainPlan plan, FoldResult fold) =>
        fold.Accepted && UnitTable.LostLink(plan.Root, plan.Stages.Select(stage => stage.Operator)) is { } lost
            ? FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, lost)
            : fold;

    private static int? OpenFromEnd(ChainPlan plan)
    {
        var leaves = LeavesFromEnd(plan);
        for (var index = 0; index < plan.Stages.Length; index++)
        {
            if (RefusedFromEnd(plan, index, leaves))
            {
                return index;
            }
        }

        return null;
    }

    private static bool LeavesFromEnd(ChainPlan plan) =>
        plan.Stages.Length > 0 && (plan.Stages[0].Origin == OperatorKind.SkipLast
            || (plan.Root == RootKind.List && (plan.Stages[0].Viewed
                || OperatorTraits.Indexed(plan.Stages[0].Operator))));

    private static bool RefusedFromEnd(ChainPlan plan, int index, bool leaves)
    {
        var origin = plan.Stages[index].Origin;
        var refused = origin is not null && (plan.TypeParameters.Length > 0 || (index > 0 && leaves));
        return refused || (index > 0 && origin == OperatorKind.SkipLast && !FromEndChoice.Offered(plan, index));
    }

    private static int? Bodiless(ChainPlan plan) =>
        DefaultedChoice.Offered(plan) && !Evaluate(DefaultedChoice.Rest(plan)).Accepted ? 0 : SteppedRange(plan);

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
        && plan.Stages.All(stage => !OperatorTraits.Later(stage.Operator))
        && plan.Stages.All(stage =>
            stage.ArgumentKind != ArgumentKind.Range && stage.OperandRoot != RootKind.Collection
            && !(stage.OperandRoot is { } operand && RootTraits.Generated(operand)));

    private static bool MixesIndexes(ChainPlan plan) =>
        plan.Stages.Any(stage => OperatorTraits.Indexed(stage.Operator))
        && plan.Stages.Any(stage => stage.ArgumentKind != ArgumentKind.Delegate);

    private static FoldResult Folded(ChainPlan plan)
    {
        if (plan.Collection is not { } collection)
        {
            return StoredTerminal.Answers(plan)
                ? FoldResult.Accept(UnitTable.Start(plan.Root))
                : Folded(plan, plan.Root);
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
            string[] texts = [stage.ArgumentType, stage.ResultElementType, stage.Consumed ?? stage.ResultElementType,
                .. stage.TypeArguments, .. stage.Rest.Select(argument => argument.Type)];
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

    private static bool IsEmitted(UnitState state, ChainPlan plan) => StoredTerminal.Answers(plan)
        || (state.Answer(plan.Terminal.Kind) is { } emission
            && (IsOwn(plan) || EmissionRequirements.Met(emission, plan) || Reversing(state, plan.Terminal.Kind))
            && !UnreadBehindLater(plan)
            && !UnwalkedParts(state, plan)
            && !SearchesAnIterator(state, plan)
            && !CountsBothSources(state, plan)
            && !MisreadsBackward(state, plan));

    private static bool UnreadBehindLater(ChainPlan plan) =>
        plan.Stages.Any(stage => OperatorTraits.Later(stage.Operator))
        && (CountsBackUnread(plan) || RootTraits.Generated(plan.Root)
            || plan.Stages.Any(stage => stage.OperandRoot is { } operand && RootTraits.Generated(operand)));

    // From the end, only Index, Chunk and DefaultIfEmpty of the later links are read.
    private static bool CountsBackUnread(ChainPlan plan) => TerminalForms.CountsFromEnd(plan.Terminal)
        && plan.Stages.Any(stage => OperatorTraits.Later(stage.Operator) && stage.Operator is not (OperatorKind.Index
            or OperatorKind.Chunk or OperatorKind.DefaultIfEmpty or OperatorKind.DefaultIfEmptyValue));

    private static bool Reversing(UnitState state, TerminalKind terminal) =>
        state.Kind == UnitKind.ReversedSequence && terminal == TerminalKind.Any;

    private static bool MisreadsBackward(UnitState state, ChainPlan plan) =>
        state.Kind == UnitKind.ReversedSequence && BackwardWalk.Walks(plan.Terminal.Kind)
        && !EmissionRequirements.Met(UnitRows.Enumerated[plan.Terminal.Kind], plan);

    private static bool UnwalkedParts(UnitState state, ChainPlan plan) =>
        state.IsWrapper && !state.OverACollection && plan.TypeParameters.Length > 0 && plan.Stages.Length > 1
        && EmissionWalks.Opened(state, plan.Terminal.Kind) is null;

    private static bool IsOwn(ChainPlan plan) => plan.Stages.Length == 0 && OwnTerminal.Answers(plan);

    private static bool SearchesAnIterator(UnitState state, ChainPlan plan) =>
        state is { Kind: UnitKind.Concat2, OverACollection: true }
        && plan.Terminal.Kind is TerminalKind.Any or TerminalKind.Last or TerminalKind.LastOrDefault
        && !Wrapping.OperandSearchable(plan);

    private static bool CountsBothSources(UnitState state, ChainPlan plan) =>
        state.HasWrapper && state.OverACollection && TerminalForms.CountsFromEnd(plan.Terminal);

    private static bool ArgumentsUnderstood(ChainPlan plan) =>
        plan.Terminal.Arguments.All(argument => TypeText.IsUnderstood(argument.TypeText));
}
