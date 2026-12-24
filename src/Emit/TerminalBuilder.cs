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

    private const string Chain = "chain";
    private const string LevelName = "level";
    private const string RuntimeFeature = "global::System.Runtime.CompilerServices.RuntimeFeature";

    private static readonly HashSet<TerminalEmission> Unwalked =
    [
        TerminalEmission.AnyCheapLength,
        TerminalEmission.LastAtEnd,
        TerminalEmission.LastOrDefaultAtEnd,
        TerminalEmission.ElementAtIndexed,
        TerminalEmission.ElementAtOrDefaultIndexed,
        TerminalEmission.WindowCount,
        TerminalEmission.WindowSingle,
        TerminalEmission.WindowSingleOrDefault,
        TerminalEmission.WrappedCount,
        TerminalEmission.WrappedToList,
    ];

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, TerminalExit, IEnumerable<CsStatement>>>
        Bodies = new()
    {
        { TerminalEmission.FusedCount, AccumulatingTerminal.Statements },
        { TerminalEmission.FusedSum, AccumulatingTerminal.Statements },
        { TerminalEmission.FusedToList, ToListTerminal.Statements },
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
        { TerminalEmission.WrappedCount, WrappedTerminal.Count },
        { TerminalEmission.WrappedSum, AccumulatingTerminal.Statements },
        { TerminalEmission.WrappedToList, WrappedTerminal.ToList },
    };

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var terminal = shape.Plan.Terminal;
        var method = TakesCarrier(shape)
            ? Signature(type, shape, shape.TerminalMethod, shape.Carrier)
            : Signature(type, shape, shape.TerminalMethod);
        method = shape.PerSite
            ? method.Attribute(LocationAttribute.Usage(terminal.Location)).Attribute(SiteBuilder.Inlined())
            : method.Generic(ChainShape.SiteTag)
                .Parameter(Cs.Nullable(shape.RootLevel.Carrier), ChainShape.SlotName, "ref");
        return method.Body([.. Interception(shape)]).End();
    }

    private static IEnumerable<CsStatement> Interception(ChainShape shape)
    {
        var source = Cs.Id("source");
        var arrays = EmptyArray.Applies(shape);
        if (shape.ThroughInterface)
        {
            return InterfaceCall.Statements(shape, source);
        }

        var slot = shape.RootLevel.PutSlot;
        var link = Cs.Id(Link);
        if (TakesCarrier(shape))
        {
            return Statements(shape, link, slot);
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
        EmptyArray.InInterceptor(shape) || shape.LeavesForeignLists;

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
        var body = Statements(shape, NodeFactory.This(), shape.RootLevel.PutSlot);
        return Walks(shape)
            ? Instance(StaticBody(type, shape), shape, [UnderJit(shape), .. body])
            : Instance(type, shape, body);
    }

    private static bool Walks(ChainShape shape) =>
        shape.Plan.Root != RootKind.List
        && !(shape.Emission is { } emission && Unwalked.Contains(emission))
        && !EarlyExitTerminal.ReadsFront(shape);

    private static TypeBuilder<FileBuilder> StaticBody(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var method = type.Method(result, shape.TerminalMethod).Internal().Static().Parameter(shape.Carrier, Link);
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.Parameter(Cs.Nullable(shape.RootLevel.Carrier), ChainShape.SlotName, "ref")
            .Body([.. Statements(shape, Cs.Id(Link), Cs.Id(ChainShape.SlotName))]).End();
    }

    // NativeAOT reads the test as false and runs the statements that follow it: the extra call costs there.
    private static CsStatement UnderJit(ChainShape shape)
    {
        CsExpression[] passed =
        [
            NodeFactory.This(),
            .. shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name)),
            NodeFactory.Ref(shape.RootLevel.PutSlot),
        ];
        var jit = NodeFactory.TypeReference(Cs.Type(RuntimeFeature)).Member("IsDynamicCodeSupported");
        return Cs.If(jit, Cs.Body(Cs.Return(Cs.Id(shape.TerminalMethod).Call(passed))));
    }

    private static TypeBuilder<FileBuilder> Instance(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        IEnumerable<CsStatement> body)
    {
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var method = type.Method(result, TerminalInterface.Method(shape)).Public();
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.Body([.. body]).End();
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression carrier, CsExpression slot)
    {
        var chain = Cs.Id(Chain);
        yield return Cs.Local(shape.Carrier, Chain, carrier);
        foreach (var argument in shape.CheckedArguments)
        {
            yield return ArgumentChecks.Releasing(shape, chain, argument.Name, slot);
        }

        foreach (var statement in CarrierRelease.Walk(shape, chain, LevelName))
        {
            yield return statement;
        }

        var source = NodeFactory.NullForgiving(Holder(shape, 1).Member(ChainShape.SourceFieldName));
        yield return DeadSkip.Source(shape, source);
        foreach (var stage in shape.LoadedStages)
        {
            var held = Holder(shape, shape.HolderLevel(stage)).Member(shape.Field(stage));
            yield return Cs.Local(
                shape.Delegate(stage),
                shape.Local(stage),
                shape.IsDelegate(stage) ? NodeFactory.NullForgiving(held) : held);
        }

        foreach (var statement in Released(shape, chain, slot))
        {
            yield return statement;
        }

        foreach (var statement in Answered(shape))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Answered(ChainShape shape) =>
        shape.WalksWindow ? WindowTerminal.Statements(shape, Body)
        : shape.WalksSkipTake ? SkipTakeTerminal.Statements(shape, Body)
        : Body(shape);

    private static IEnumerable<CsStatement> Released(ChainShape shape, CsExpression chain, CsExpression slot) =>
        shape.Level > 1
            ? CarrierRelease.Flatten(shape, level => Holder(shape, level), slot)
            : CarrierRelease.Statements(shape, chain, slot);

    private static CsExpression Holder(ChainShape shape, int level) =>
        CarrierRelease.Holder(shape, Cs.Id(Chain), level, LevelName);

    private static IEnumerable<CsStatement> Body(ChainShape shape)
    {
        var exit = TerminalExit.Of(shape);
        return shape.Emission is { } emission && Bodies.TryGetValue(emission, out var body)
            ? body(shape, exit)
            : AccumulatingTerminal.Statements(shape, exit);
    }
}
