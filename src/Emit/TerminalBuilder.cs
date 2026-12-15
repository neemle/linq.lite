using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TerminalBuilder
{
    private const string Chain = "chain";

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, IEnumerable<CsStatement>>> Bodies = new()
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
        { TerminalEmission.SingleElement, FullScanTerminal.Single },
        { TerminalEmission.SingleOrDefaultElement, FullScanTerminal.Single },
        { TerminalEmission.SingleMatch, FullScanTerminal.Single },
        { TerminalEmission.SingleOrDefaultMatch, FullScanTerminal.Single },
        { TerminalEmission.ElementAtIndexed, ElementAtTerminal.Closed },
        { TerminalEmission.ElementAtOrDefaultIndexed, ElementAtTerminal.Closed },
        { TerminalEmission.ElementAtCounted, ElementAtTerminal.Closed },
        { TerminalEmission.ElementAtOrDefaultCounted, ElementAtTerminal.Closed },
        { TerminalEmission.ContainsValue, EarlyExitTerminal.Statements },
    };

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var terminal = shape.Plan.Terminal;
        var method = Signature(type, shape, shape.TerminalMethod);
        method = shape.PerSite
            ? method.Attribute(LocationAttribute.Usage(terminal.Location)).Attribute(SiteBuilder.Inlined())
            : method.Generic(ChainShape.SiteTag).Parameter(Cs.Nullable(shape.Carrier), ChainShape.SlotName, "ref");
        var source = Cs.Id("source");
        var through = NodeFactory.Cast(TerminalInterface.Type(shape), source).Member(TerminalInterface.Method(shape));
        var body = shape.ThroughInterface
            ? [Cs.Return(through.Call([.. terminal.Arguments.Select(argument => Cs.Id(argument.Name))]))]
            : Statements(shape, NodeFactory.Cast(shape.Carrier, NodeFactory.NullForgiving(source)));
        return method.Body([.. body]).End();
    }

    public static MethodBuilder<TypeBuilder<FileBuilder>> Signature(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name)
    {
        var terminal = shape.Plan.Terminal;
        var method = type
            .Method(TypeText.Parse(terminal.ResultType), name).Public().Static()
            .Parameter(shape.TerminalSequence, "source", "this");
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
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var method = type.Method(result, TerminalInterface.Method(shape)).Public();
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.Body([.. Statements(shape, NodeFactory.This())]).End();
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression carrier)
    {
        var chain = Cs.Id(Chain);
        yield return Cs.Local(shape.Carrier, Chain, carrier);
        foreach (var argument in shape.CheckedArguments)
        {
            yield return ArgumentChecks.Releasing(shape, chain, argument.Name);
        }

        for (var level = shape.Level - 1; level >= 1; level--)
        {
            var previous = NodeFactory.NullForgiving(Holder(shape, level + 1).Member(StepClass.Previous));
            yield return Cs.Var(LevelName(level), previous);
        }

        var source = NodeFactory.NullForgiving(Holder(shape, 1).Member(ChainShape.SourceFieldName));
        yield return shape.IteratesSpan
            ? Cs.Var(ChainShape.ItemsName, ToListNames.Marshal("AsSpan").Call(source))
            : Cs.Local(shape.Root, ChainShape.ItemsName, source);
        foreach (var stage in shape.LoadedStages)
        {
            var holder = Holder(shape, shape.HolderLevel(stage));
            yield return Cs.Local(
                shape.Delegate(stage),
                shape.Local(stage),
                NodeFactory.NullForgiving(holder.Member(shape.Field(stage))));
        }

        foreach (var statement in Released(shape, chain))
        {
            yield return statement;
        }

        foreach (var statement in Body(shape))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Released(ChainShape shape, CsExpression chain) =>
        shape.Level > 1
            ? CarrierRelease.Flatten(shape, level => Holder(shape, level))
            : CarrierRelease.Statements(shape, chain);

    private static string LevelName(int level) => "level" + level;

    private static CsExpression Holder(ChainShape shape, int level) =>
        Cs.Id(level == shape.Level ? Chain : LevelName(level));

    private static IEnumerable<CsStatement> Body(ChainShape shape) =>
        shape.Emission is { } emission && Bodies.TryGetValue(emission, out var body)
            ? body(shape)
            : AccumulatingTerminal.Statements(shape);
}
