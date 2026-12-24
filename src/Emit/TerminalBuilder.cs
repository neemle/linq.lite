using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TerminalBuilder
{
    public const string Link = "link";

    public const string Chain = "chain";

    public const string LevelName = "level";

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
        var body = Interception(shape, TakesCarrier(shape));
        if (!shape.PerSite)
        {
            return SizedFill.AddTo(Shared(method, shape).Body([.. body]).End(), shape);
        }

        var own = SiteOwn(method, shape).Body([.. shape.Compact ? [] : OfSite(shape), .. body]).End();
        return SizedFill.InTheInterceptors(shape) ? SizedFill.AddTo(own, shape) : own;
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
        return shape.ThroughInterface && !shape.Stepped
            ? method.Attribute(InterfaceCall.Compiled(shape))
            : method;
    }

    // The interceptor calls the carrier itself, unless the accumulator has to be read as another type on the way.
    private static bool Asked(ChainShape shape) => shape is { Compact: true, PerSite: true, Declared: null };

    private static IEnumerable<CsStatement> OfSite(ChainShape shape) => StandDown.Terminal(
        shape,
        TerminalInterface.Type(shape),
        (compact, carrier) =>
        {
            var arguments = compact.Signature.Arguments.Select(argument => Cs.Id(argument.Name));
            return Asked(compact)
                ? carrier.Member(TerminalInterface.Method(compact)).Call([.. arguments])
                : NodeFactory
                    .GenericName(compact.TerminalMethod, compact.TerminalParameters.Select(Cs.TypeParameter))
                    .Call([Cs.Id("source"), .. arguments]);
        });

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
        if (linkGiven)
        {
            return Statements(shape, link, slot);
        }

        if (shape.LeavesIndexedLists || shape.LeavesAtTheLink)
        {
            var carried = ForeignList.Carried(shape.Carrier, Link, StandDown.Returned(shape));
            return [.. carried, .. Statements(shape, link, slot)];
        }

        if (!arrays)
        {
            return Statements(shape, NodeFactory.Cast(shape.Carrier, NodeFactory.NullForgiving(source)), slot);
        }

        return
        [
            Cs.Local(Cs.Nullable(shape.Carrier), Link, NodeFactory.As(shape.Carrier, source)),
            EmptyArray.Terminal(shape, link),
            .. Statements(shape, link, slot),
        ];
    }

    // The interceptor has tested the source and hands on the carrier it is.
    public static bool TakesCarrier(ChainShape shape) =>
        EmptyArray.InInterceptor(shape) || shape.LeavesAtTheLink;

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
            return Instance(type, shape, Statements(shape, self, slot));
        }

        IEnumerable<CsStatement> body =
            [.. Tested(shape, self, slot), UnderJit(shape), .. Untested(shape, self, slot)];
        return Instance(StaticBody(type, shape), shape, body);
    }

    private static bool Walks(ChainShape shape) =>
        shape.Plan.Root == RootKind.Array
        && !Failures.Throws(shape.Plan.Terminal.Kind)
        && !(shape.Emission is { } emission && Unwalked.Contains(emission))
        && !(shape.IsWindow && shape.Plan.Terminal.Kind is TerminalKind.First or TerminalKind.FirstOrDefault);

    private static TypeBuilder<FileBuilder> StaticBody(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var method = type.Method(result, shape.TerminalMethod).Internal().Static().Parameter(shape.Carrier, Link);
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.Parameter(Cs.Nullable(shape.RootLevel.Carrier), ChainShape.SlotName, "ref")
            .Body([.. Untested(shape, Cs.Id(Link), Cs.Id(ChainShape.SlotName))]).End();
    }

    private static CsStatement UnderJit(ChainShape shape)
    {
        CsExpression[] passed =
        [
            NodeFactory.This(),
            .. shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name)),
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

        return method.Body([.. body]).End();
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression carrier, CsExpression slot)
    {
        var chain = Cs.Id(Chain);
        return [Held(shape, carrier), .. Tested(shape, chain, slot), .. Walked(shape, chain, slot)];
    }

    private static CsStatement[] Untested(ChainShape shape, CsExpression carrier, CsExpression slot) =>
        [Held(shape, carrier), .. Walked(shape, Cs.Id(Chain), slot)];

    private static CsStatement Held(ChainShape shape, CsExpression carrier) =>
        Cs.Local(shape.Carrier, Chain, carrier);

    private static IEnumerable<CsStatement> Tested(ChainShape shape, CsExpression chain, CsExpression slot) =>
        shape.CheckedArguments.Select(argument => ArgumentChecks.Releasing(shape, chain, argument.Name, slot));

    private static IEnumerable<CsStatement> Walked(ChainShape shape, CsExpression chain, CsExpression slot)
    {
        foreach (var statement in CarrierRelease.Walk(shape, chain, LevelName))
        {
            yield return statement;
        }

        var source = NodeFactory.NullForgiving(Holder(shape, 1).Member(ChainShape.SourceFieldName));
        yield return RunTimeRoot.Held(shape, source);
        foreach (var statement in Loaded(shape))
        {
            yield return statement;
        }

        var released = Released(shape, chain, slot).ToList();
        foreach (var statement in Handback.Terminal(shape, level => Holder(shape, level), released).Concat(released))
        {
            yield return statement;
        }

        foreach (var statement in RunTimeRoot.Choosing(shape, Answered))
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> Answered(ChainShape shape) => shape.Choices is { } choices
        ? choices.Answered(
            shape,
            form => RootNarrowing.Applied(form).Concat(Bounds(form)).Concat(Answer(form, TerminalExit.Of(form))))
        : RangeBounds.Choosing(shape, plan => Bounds(plan)
            .Concat(DeadSkip.Choosing(plan, leaf => Answer(leaf, TerminalExit.Of(leaf)))));

    private static IEnumerable<CsStatement> Bounds(ChainShape shape)
    {
        CsExpression Held(int stage) => Cs.Id(shape.Local(stage));
        var length = DeadSkip.Length(shape);
        var past = shape.Plan is { Root: RootKind.Listed, Collection.IsExact: false }
            ? Cs.Body([.. Past(shape)])
            : null;
        return shape.Groups.Where(group => !Pulled(shape, group)).SelectMany(group => group.Window
            ? WindowBounds.Fold(shape, group.Links, Held, length, past)
            : SkipTakeBounds.Fold(
                shape, group, group.Links, Held, group == shape.Groups[^1] && SkipTakeTerminal.Nests(shape)));
    }

    private static IEnumerable<CsStatement> Past(ChainShape shape) => shape.DefersSelector
        ? [Cs.Return(Cs.Id(shape.Plan.Terminal.Arguments[0].Name))]
        : EmptyArray.Absent(shape);

    private static bool Pulled(ChainShape shape, PartitionGroup group) =>
        group.Links.Any(link => shape.Form(link) == RangeForm.Counted);

    public static IEnumerable<CsStatement> Answer(ChainShape shape, TerminalExit exit) =>
        shape.IsWindow ? WindowTerminal.Statements(shape, exit, Body)
        : shape.IsSkipTake || shape.IsIteratorSelect ? SkipTakeTerminal.Statements(shape, exit, Body)
        : Body(shape, exit);

    public static IEnumerable<CsStatement> Loaded(ChainShape shape)
    {
        foreach (var stage in shape.LoadedStages)
        {
            var held = Holder(shape, shape.HolderLevel(stage)).Member(shape.Field(stage));
            yield return Cs.Local(
                shape.HeldType(stage),
                shape.Local(stage),
                shape.IsDelegate(stage) || shape.IsSequence(stage) ? NodeFactory.NullForgiving(held) : held);
        }
    }

    private static IEnumerable<CsStatement> Released(ChainShape shape, CsExpression chain, CsExpression slot) =>
        shape.Level > 1
            ? CarrierRelease.Flatten(shape, level => Holder(shape, level), slot)
            : CarrierRelease.Statements(shape, chain, slot);

    public static CsExpression Holder(ChainShape shape, int level) =>
        CarrierRelease.Holder(shape, Cs.Id(Chain), level, LevelName);

    private static IEnumerable<CsStatement> Body(ChainShape shape, TerminalExit exit) =>
        shape.Emission is { } emission && Bodies.TryGetValue(emission, out var body)
            ? body(shape, exit)
            : AccumulatingTerminal.Statements(shape, exit);
}
