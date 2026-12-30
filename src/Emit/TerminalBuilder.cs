using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The interceptor calls the carrier itself, casting only where a type must be read back as what it is.
internal static class TerminalBuilder
{
    public const string Link = "link";

    public const string Chain = "chain";

    public const string LevelName = "level";

    private const string Native = "Native";

    private static readonly HashSet<TerminalEmission> Unwalked =
    [
        TerminalEmission.AnyCheapLength,
        TerminalEmission.LastAtEnd,
        TerminalEmission.LastOrDefaultAtEnd,
        TerminalEmission.ElementAtIndexed,
        TerminalEmission.ElementAtOrDefaultIndexed,
    ];

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, TerminalExit, IEnumerable<CsStatement>>>
        Bodies = new()
    {
        { TerminalEmission.FusedCount, AccumulatingTerminal.Statements },
        { TerminalEmission.FusedSum, AccumulatingTerminal.Statements },
        { TerminalEmission.FusedToList, ToListTerminal.Statements },
        { TerminalEmission.GrownToList, GrownToListTerminal.Statements },
        { TerminalEmission.FusedCountPredicate, PredicateTerminal.Statements },
        { TerminalEmission.FusedAnyPredicate, PredicateTerminal.Statements },
        { TerminalEmission.FusedAllPredicate, PredicateTerminal.Statements },
        { TerminalEmission.AnyCheapLength, CheapLengthTerminal.Statements },
        { TerminalEmission.AnyFirstPass, EarlyExitTerminal.Statements },
        { TerminalEmission.FirstFound, EarlyExitTerminal.Statements },
        { TerminalEmission.FirstOrDefaultFound, EarlyExitTerminal.Statements },
        { TerminalEmission.LastFromEnd, FromEndTerminal.Closed },
        { TerminalEmission.LastOrDefaultFromEnd, FromEndTerminal.Closed },
        { TerminalEmission.LastAtEnd, AtEndTerminal.Closed },
        { TerminalEmission.LastOrDefaultAtEnd, AtEndTerminal.Closed },
        { TerminalEmission.LastFullScan, FullScanTerminal.Closed },
        { TerminalEmission.LastOrDefaultFullScan, FullScanTerminal.Closed },
        { TerminalEmission.FirstMatch, EarlyExitTerminal.Statements },
        { TerminalEmission.FirstOrDefaultMatch, EarlyExitTerminal.Statements },
        { TerminalEmission.LastMatch, FullScanTerminal.Matching },
        { TerminalEmission.LastOrDefaultMatch, FullScanTerminal.Matching },
        { TerminalEmission.SingleElement, FullScanTerminal.Matching },
        { TerminalEmission.SingleOrDefaultElement, FullScanTerminal.Matching },
        { TerminalEmission.SingleMatch, FullScanTerminal.Matching },
        { TerminalEmission.SingleOrDefaultMatch, FullScanTerminal.Matching },
        { TerminalEmission.ElementAtIndexed, ElementAtTerminal.Closed },
        { TerminalEmission.ElementAtOrDefaultIndexed, ElementAtTerminal.Closed },
        { TerminalEmission.ElementAtCounted, ElementAtTerminal.Closed },
        { TerminalEmission.ElementAtOrDefaultCounted, ElementAtTerminal.Closed },
        { TerminalEmission.ContainsValue, EarlyExitTerminal.Statements },
        { TerminalEmission.FusedToArray, ToArrayTerminal.Statements },
        { TerminalEmission.FusedMin, ExtremeTerminal.Statements },
        { TerminalEmission.FusedMax, ExtremeTerminal.Statements },
        { TerminalEmission.FusedAggregate, FoldTerminal.Statements },
        { TerminalEmission.FusedAggregateSeed, FoldTerminal.Statements },
        { TerminalEmission.FusedAggregateSelector, FoldTerminal.Statements },
        { TerminalEmission.FusedToHashSet, ToHashSetTerminal.Statements },
        { TerminalEmission.FusedToDictionary, ToDictionaryTerminal.Statements },
        { TerminalEmission.FusedSequenceEqual, SequenceEqualTerminal.Statements },
        { TerminalEmission.SkipTakeLast, FullScanTerminal.Matching },
        { TerminalEmission.SkipTakeLastOrDefault, FullScanTerminal.Matching },
        { TerminalEmission.IteratorSelectLast, FullScanTerminal.Trailing },
        { TerminalEmission.IteratorSelectLastOrDefault, FullScanTerminal.Trailing },
        { TerminalEmission.ListedElementAt, ListedTerminal.At },
        { TerminalEmission.ListedLastMatch, ListedTerminal.LastMatch },
        { TerminalEmission.ListedLastOrDefaultMatch, ListedTerminal.LastMatch },
        { TerminalEmission.WrappedCount, WrappedTerminal.Count },
        { TerminalEmission.WrappedCountOver, WrappedTerminal.CountOver },
        { TerminalEmission.WrappedSum, AccumulatingTerminal.Statements },
        { TerminalEmission.WrappedToList, WrappedTerminal.ToList },
        { TerminalEmission.WrappedToListCounted, WrappedToList.Counted },
        { TerminalEmission.WrappedToListBuffered, WrappedToList.Buffered },
        { TerminalEmission.WrappedToListFilled, WrappedToList.Filled },
        { TerminalEmission.WrappedAnyCounted, PartTerminal.AnyCounted },
        { TerminalEmission.WrappedAny, PartTerminal.Any },
        { TerminalEmission.WrappedFirst, PartTerminal.First },
        { TerminalEmission.WrappedFirstOrDefault, PartTerminal.First },
        { TerminalEmission.WrappedLast, PartTerminal.Last },
        { TerminalEmission.WrappedLastOrDefault, PartTerminal.Last },
        { TerminalEmission.WrappedElementAt, PartTerminal.At },
        { TerminalEmission.WrappedElementAtOrDefault, PartTerminal.At },
        { TerminalEmission.WrappedContains, PartTerminal.Contains },
        { TerminalEmission.WrappedToArray, WrappedToArray.Sized },
        { TerminalEmission.WrappedToArrayBuffered, WrappedToArray.Buffered },
        { TerminalEmission.FusedReduce, ReducingTerminal.Statements },
        { TerminalEmission.RootCount, RootTerminal.Count },
        { TerminalEmission.MappedCount, RootTerminal.MappedCount },
        { TerminalEmission.RepeatToList, RootTerminal.RepeatToList },
        { TerminalEmission.RootSingle, RootTerminal.Single },
        { TerminalEmission.RootSingleOrDefault, RootTerminal.Single },
        { TerminalEmission.RootLastMatch, RootTerminal.LastMatch },
        { TerminalEmission.RootLastOrDefaultMatch, RootTerminal.LastMatch },
        { TerminalEmission.RangeContains, RootTerminal.RangeContains },
        { TerminalEmission.RepeatContains, RootTerminal.RepeatContains },
        { TerminalEmission.RangeToArray, RootTerminal.RangeToArray },
        { TerminalEmission.RangeToList, RootTerminal.RangeToList },
        { TerminalEmission.RepeatToArray, RootTerminal.RepeatToArray },
        { TerminalEmission.RootMin, RootTerminal.Extreme },
        { TerminalEmission.RootMax, RootTerminal.Extreme },
        { TerminalEmission.WrappedCall, Wrapping.Called },
    };

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (shape.OwnFrame || Asked(shape))
        {
            return SizedFill.AddTo(type, shape);
        }

        var method = TakesCarrier(shape)
            ? Signature(type, shape, shape.TerminalMethod, shape.Carrier)
            : Signature(type, shape, shape.TerminalMethod);
        if (!shape.PerSite)
        {
            return SizedFill.AddTo(Walk(method, shape), shape);
        }

        var body = Interception(shape, TakesCarrier(shape));
        var own = SiteOwn(method, shape).Body([.. shape.Compact ? [] : OfSite(shape), .. body]).End();
        return SizedFill.InTheInterceptors(shape) ? SizedFill.AddTo(own, shape) : own;
    }

    private static TypeBuilder<FileBuilder> Walk(
        MethodBuilder<TypeBuilder<FileBuilder>> method,
        ChainShape shape)
    {
        var apart = ThrownByTheCaller.Slotted(shape);
        var walked = apart ? shape.HandingBackMissing() : shape;
        method = Shared(method, walked);
        method = apart ? ThrownByTheCaller.Flagged(method) : method;
        return method.Body([.. Interception(walked, TakesCarrier(walked))]).End();
    }

    private static MethodBuilder<TypeBuilder<FileBuilder>> Shared(
        MethodBuilder<TypeBuilder<FileBuilder>> method,
        ChainShape shape) => method.Generic(ChainShape.SiteTag)
        .Parameter(Cs.Nullable(shape.RootLevel.Carrier), ChainShape.SlotName, "ref");

    private static MethodBuilder<TypeBuilder<FileBuilder>> SiteOwn(
        MethodBuilder<TypeBuilder<FileBuilder>> method,
        ChainShape shape)
    {
        method = shape.Compact ? method : method.Attribute(LocationAttribute.Usage(shape.Plan.Terminal.Location));
        return shape.ThroughInterface && !shape.Stepped ? method.Attribute(InterfaceCall.Compiled(shape))
            : ThrownByTheCaller.Applies(shape) ? method.Attribute(SiteBuilder.Inlined())
            : method;
    }

    private static bool Asked(ChainShape shape) =>
        shape is { Compact: true, PerSite: true, Declared: null, ThroughInterface: true };

    private static IEnumerable<CsStatement> OfSite(ChainShape shape) => StandDown.Terminal(
        shape,
        shape.ThroughInterface ? TerminalInterface.Type(shape) : shape.Carrier,
        (compact, carrier) =>
        {
            var arguments = compact.Signature.Arguments.Select(argument => Cs.Id(argument.Name));
            var answer = Asked(compact)
                ? carrier.Member(TerminalInterface.Method(compact)).Call([.. arguments])
                : Named(compact).Call([Cs.Id("source"), .. arguments]);
            return [Cs.Return(answer)];
        });

    private static CsExpression Named(ChainShape shape) => shape.TerminalParameters.Any()
        ? NodeFactory.GenericName(shape.TerminalMethod, shape.TerminalParameters.Select(Cs.TypeParameter))
        : Cs.Id(shape.TerminalMethod);

    public static TypeBuilder<FileBuilder> AddSiteTo(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name,
        Location location,
        IEnumerable<CsStatement> mode)
    {
        var method = Signature(type, shape, name).Attribute(LocationAttribute.Usage(location));
        method = shape.FillsAWindow ? method.Attribute(SiteBuilder.Inlined()) : method;
        return method.Body([.. mode, .. Interception(shape, false)]).End();
    }

    private static IEnumerable<CsStatement> Interception(ChainShape shape, bool linkGiven)
    {
        var source = Cs.Id("source");
        var arrays = EmptyArray.Applies(shape);
        if (shape.ThroughInterface)
        {
            return shape.Stepped
                ? SteppedForm.Statements(shape, source)
                : InterfaceCall.Statements(shape, source);
        }

        var slot = shape.RootPutSlot;
        var link = Cs.Id(Link);
        var chain = Cs.Id(Chain);
        if (linkGiven)
        {
            return Statements(shape, link, slot);
        }

        if (HandedOn.Applies(shape))
        {
            return HandedOn.Before(shape, source, Chain, [.. Statements(shape, chain, slot)]);
        }

        if (shape.TakesReturned)
        {
            var carried = ForeignList.Carried(source, shape.Carrier, Chain, EmptyArray.Uncarried(shape));
            return [.. carried, .. Statements(shape, chain, slot)];
        }

        if (shape.LeavesAtTheLink)
        {
            var foreign = ForeignList.Terminal(shape, source);
            return [.. ForeignList.Carried(source, shape.Carrier, Chain, foreign), .. Statements(shape, chain, slot)];
        }

        if (!arrays)
        {
            return Statements(shape, NodeFactory.Cast(shape.Carrier, Cast(shape, source)), slot);
        }

        return
        [
            Cs.Local(Cs.Nullable(shape.Carrier), Chain, NodeFactory.As(shape.Carrier, source)),
            EmptyArray.Terminal(shape, chain),
            .. Statements(shape, chain, slot),
        ];
    }

    private static CsExpression Cast(ChainShape shape, CsExpression source) => shape.Plan.Unwritten is null
        ? NodeFactory.NullForgiving(source)
        : NodeFactory.Cast(Cs.Type("object"), NodeFactory.NullForgiving(source));

    public static bool TakesCarrier(ChainShape shape) =>
        !shape.PerSite && (EmptyArray.Applies(shape) || shape.LeavesAtTheLink);

    public static MethodBuilder<TypeBuilder<FileBuilder>> Signature(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name,
        CsType? carrier = null)
    {
        var terminal = shape.Signature;
        var method = type.Method(TypeText.Parse(terminal.ResultType), name).Public().Static();
        method = carrier is null
            ? method.Parameter(shape.TerminalSequence, "source", "this")
            : method.Parameter(carrier, Link);
        foreach (var argument in terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        foreach (var parameter in shape.TerminalParameters)
        {
            method = method.Generic(parameter);
        }

        return method;
    }

    public static TypeBuilder<FileBuilder> AddInstanceTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        type = SizedFill.AddTo(type, shape);
        var self = NodeFactory.This();
        var slot = shape.RootPutSlot;
        if (!Walks(shape))
        {
            var handed = ThrownByTheCaller.Carried(shape) ? shape.HandingBackMissing() : shape;
            return Instance(type, handed, Statements(handed, self, slot));
        }

        List<CsStatement> walked = [.. Untested(shape, self, slot)];
        type = walked.Where(IsHelper).Aggregate(type, (members, helper) => members.Add(Shared(helper.Function!)));
        type = Precompiled(type, shape, walked.Where(line => !IsHelper(line)));
        var precompiled = Cs.Return(Cs.Id(shape.TerminalMethod + Native).Call(Passed(shape)));
        IEnumerable<CsStatement> body = [.. Tested(shape, self, slot), UnderJit(shape), precompiled];
        return Instance(StaticBody(type, shape), shape, body);
    }

    private static TypeBuilder<FileBuilder> Precompiled(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        IEnumerable<CsStatement> walk)
    {
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var method = type.Method(result, shape.TerminalMethod + Native).Private();
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.Body([.. walk]).End();
    }

    private static CsExpression[] Passed(ChainShape shape) =>
        [.. shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name))];

    private static bool IsHelper(CsStatement statement) => statement.Kind == StatementKind.LocalFunction;

    private static CsMethod Shared(CsMethod helper) =>
        helper with { Modifiers = new Values<string>(["internal", "static"]) };

    private static bool Walks(ChainShape shape) =>
        shape.Plan.Optimized
        && shape.Plan.Root == RootKind.Array
        && shape.Upstream is null
        && !Failures.Throws(shape.Plan.Terminal.Kind)
        && !(shape.Emission is { } emission && Unwalked.Contains(emission))
        && !((shape.Cut == 0 || MapsOnly(shape)) && AnswersAtTheFirstElement(shape.Plan.Terminal.Kind));

    private static bool MapsOnly(ChainShape shape) =>
        shape.Plan.Stages.All(stage => OperatorTraits.Maps(stage.Operator));

    private static bool AnswersAtTheFirstElement(TerminalKind kind) =>
        kind is TerminalKind.Any or TerminalKind.First or TerminalKind.FirstOrDefault;

    private static TypeBuilder<FileBuilder> StaticBody(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var method = type.Method(result, shape.TerminalMethod).Internal().Static().Parameter(shape.Carrier, Link);
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.Parameter(Cs.Nullable(shape.RootLevel.Carrier), ChainShape.SlotName, "ref")
            .Body([.. Untested(shape, Cs.Id(Link), Cs.Id(ChainShape.SlotName)).Where(line => !IsHelper(line))])
            .End();
    }

    private static CsStatement UnderJit(ChainShape shape)
    {
        CsExpression[] passed =
        [
            NodeFactory.This(),
            .. Passed(shape),
            NodeFactory.Ref(shape.RootPutSlot),
        ];
        return Cs.If(NodeFactory.DynamicCode(), Cs.Body(Cs.Return(Cs.Id(shape.TerminalMethod).Call(passed))));
    }

    private static TypeBuilder<FileBuilder> Instance(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        IEnumerable<CsStatement> body)
    {
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var method = type.Method(result, TerminalInterface.Method(shape)).Public();
        method = Walks(shape) ? InterfaceCall.Forwarding(method, shape) : method;
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        method = shape.HandsBackMissing ? ThrownByTheCaller.Flagged(method) : method;
        return method.Body([.. body]).End();
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression carrier, CsExpression slot)
    {
        var chain = Cs.Id(Chain);
        return [.. Held(shape, carrier), .. Tested(shape, chain, slot), .. Walked(shape, chain, slot)];
    }

    private static CsStatement[] Untested(ChainShape shape, CsExpression carrier, CsExpression slot) =>
        [.. Held(shape, carrier), .. Walked(shape, Cs.Id(Chain), slot)];

    private static CsStatement[] Held(ChainShape shape, CsExpression carrier) =>
        NodeFactory.IsName(carrier, Chain) ? [] : [Cs.Local(shape.Carrier, Chain, carrier)];

    private static IEnumerable<CsStatement> Tested(ChainShape shape, CsExpression chain, CsExpression slot) =>
        shape.CheckedArguments.Select(argument => shape.Compact
            ? ArgumentChecks.Chained(shape, chain, argument.Name, slot)
            : ArgumentChecks.Releasing(shape, chain, argument.Name, slot));

    private static IEnumerable<CsStatement> Walked(ChainShape shape, CsExpression chain, CsExpression slot)
    {
        foreach (var statement in CarrierRelease.Walk(shape, chain, LevelName))
        {
            yield return statement;
        }

        var source = NodeFactory.NullForgiving(Holder(shape, 1).Member(ChainShape.SourceFieldName));
        if (shape.MayEnumerateFromEnd)
        {
            yield return Cs.Local(shape.Root, IndexValueTerminal.Listed, source);
        }

        yield return HandedStart.Items(shape, source) ?? RunTimeRoot.Held(shape, source);
        foreach (var statement in Loaded(shape).Concat(CountState.Loaded(shape, level => Holder(shape, level))))
        {
            yield return statement;
        }

        var released = CarrierRelease.Flatten(shape, level => Holder(shape, level), slot).ToList();
        foreach (var statement in Handback.Terminal(shape, level => Holder(shape, level), released).Concat(released))
        {
            yield return statement;
        }

        foreach (var statement in shape.Upstream is null
            ? RunTimeRoot.Choosing(
                shape, form => FromEndChoice.Choosing(form, ended => DefaultedChoice.Choosing(ended, Answered)))
            : [Pulling(shape)])
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> Answered(ChainShape shape) =>
        shape.Choices is { } choices
            ? choices.Answered(
                shape, form => RootNarrowing.Applied(form).Concat(Bounds(form)).Concat(Whole(form)))
        : shape.Uniform ? StagedRange.Choosing(shape, Planned(shape), Whole)
        : RangeBounds.Choosing(shape, Planned);

    private static IEnumerable<CsStatement> Planned(ChainShape plan) => EmptyOperand.Choosing(plan, Bounded);

    private static IEnumerable<CsStatement> Bounded(ChainShape plan) =>
        Bounds(plan).Concat(DeadSkip.Choosing(plan, Started));

    private static IEnumerable<CsStatement> Started(ChainShape leaf) =>
        EmptyStart.Counted(leaf, TerminalExit.Of(leaf)).Concat(Whole(leaf));

    private static IEnumerable<CsStatement> Whole(ChainShape leaf) =>
        LoopKernel.Around(leaf, Answer(leaf, TerminalExit.Of(leaf)));

    private static IEnumerable<CsStatement> Bounds(ChainShape shape)
    {
        if (!shape.AsWritten)
        {
            return [];
        }

        CsExpression Held(int stage) => Cs.Id(shape.Local(stage));
        var length = DeadSkip.Length(shape);
        var past = shape.Plan is { Root: RootKind.Listed, Collection.IsExact: false }
            ? Cs.Body([.. EmptyArray.Absent(shape)])
            : null;
        return shape.Groups.Where(group => !Pulled(shape, group)).SelectMany(group => group.Window
            ? WindowBounds.Fold(shape, group.Links, Held, length, past)
            : SkipTakeBounds.Fold(
                shape, group, group.Links, Held, group == shape.Groups[^1] && SkipTakeTerminal.Nests(shape)));
    }

    private static bool Pulled(ChainShape shape, PartitionGroup group) =>
        group.Links.Any(link => shape.Form(link) == RangeForm.Counted);

    public static IEnumerable<CsStatement> Answer(ChainShape shape, TerminalExit exit) =>
        TerminalForms.CountsFromEnd(shape.Plan.Terminal)
            ? IndexValueTerminal.Statements(shape, exit, Positioned)
            : Positioned(shape, exit);

    private static IEnumerable<CsStatement> Positioned(ChainShape shape, TerminalExit exit) =>
        OrderedPlan.Of(shape) is { } ordered ? OrderedTerminal.Statements(ordered, exit)
        : Asking(shape, exit) is { } asked ? asked
        : GroupedTerminal.Applies(shape) ? GroupedTerminal.Statements(shape, exit)
        : ReversedRoot.Applies(shape) ? ReversedRoot.Statements(shape, exit)
        : SelectManyTerminal.Applies(shape) ? SelectManyTerminal.Statements(shape, exit)
        : shape.IsWindow ? WindowTerminal.Statements(shape, exit, Body)
        : GridPosition.Applies(shape) ? GridPosition.Statements(shape, exit)
        : shape.IsSkipTake || shape.IsIteratorSelect ? SkipTakeTerminal.Statements(shape, exit, Body)
        : Body(shape, exit);

    private static IEnumerable<CsStatement>? Asking(ChainShape shape, TerminalExit exit) =>
        PairedRoot.Applies(shape) ? PairedRoot.Statements(shape, exit)
        : DefaultedRoot.Applies(shape) ? DefaultedRoot.Statements(shape, exit)
        : DefaultedSelect.Applies(shape) ? DefaultedSelect.Statements(shape, exit, Answer)
        : ChunkAnswers.Applies(shape) ? ChunkAnswers.Statements(shape, exit)
        : ComposedTerminal.Source(shape) is { } source ? ComposedTerminal.Statements(shape, source, exit, Answer)
        : null;

    public static IEnumerable<CsStatement> Loaded(ChainShape shape)
    {
        for (var stage = 0; stage < shape.Stages; stage++)
        {
            var at = 0;
            foreach (var argument in shape.Plan.Stages[stage].Rest)
            {
                var kept = Holder(shape, shape.HolderLevel(stage)).Member(shape.RestField(stage, at));
                var type = TypeText.Parse(argument.Type);
                yield return Cs.Local(
                    type, shape.RestLocal(stage, at++),
                    Typed(shape, argument.Type, type, NodeFactory.NullForgiving(kept)));
            }
        }

        foreach (var stage in shape.LoadedStages)
        {
            var held = Holder(shape, shape.HolderLevel(stage)).Member(shape.Field(stage));
            var type = shape.HeldType(stage);
            yield return Cs.Local(
                HandedStart.Operand(shape, stage),
                shape.Local(stage),
                shape.IsReference(stage)
                    ? Typed(shape, shape.Plan.Stages[stage].ArgumentType, type, NodeFactory.NullForgiving(held))
                    : held);
        }
    }

    private static CsExpression Typed(ChainShape shape, string text, CsType type, CsExpression held) =>
        shape.Names(text) ? StageBuilder.Reinterpreted(type, held) : held;

    private static CsStatement Pulling(ChainShape shape) => Cs.Try(
        Cs.Body([.. Answered(shape)]),
        null,
        Cs.Body(Cs.Statement(DeadSkip.Held(shape).Member(StepClass.Release).Call())));

    public static CsExpression Holder(ChainShape shape, int level) =>
        CarrierRelease.Holder(shape, Cs.Id(Chain), level, LevelName);

    private static IEnumerable<CsStatement> Body(ChainShape shape, TerminalExit exit) =>
        DistinctKept.Applies(shape) ? DistinctKept.Statements(shape, exit)
        : shape.Emission is { } emission && Bodies.TryGetValue(emission, out var body)
            ? body(shape, exit)
            : AccumulatingTerminal.Statements(shape, exit);
}
