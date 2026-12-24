using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The carrier returns the interceptor one element, its end in a field: a local by reference keeps a frame (LINQ-354).
internal static class SteppedForm
{
    private const string Interface = "IStepped";
    private const string EndName = "SteppedEnd";
    private const string StepName = "SteppedStep";
    private const string Ended = "Ended";
    private const string End = "end";
    private const string Next = "Next";
    private const string Value = "value";
    internal const string Stepped = "stepped";
    private const string Index = "_index";
    internal const string Sized = "Sized";

    private static readonly HashSet<(bool Layered, bool Closed, bool Optimized)> Rows =
        [(true, false, true), (true, false, false), (true, true, false)];

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, TerminalExit, TerminalParts>>
        Terminals = new()
    {
        { TerminalEmission.FusedSum, AccumulatingTerminal.Parts },
        { TerminalEmission.FusedCountPredicate, PredicateTerminal.Parts },
        { TerminalEmission.FusedAnyPredicate, PredicateTerminal.Parts },
        { TerminalEmission.FusedAllPredicate, PredicateTerminal.Parts },
        { TerminalEmission.FusedAggregate, FoldTerminal.Parts },
        { TerminalEmission.FusedAggregateSeed, FoldTerminal.Parts },
        { TerminalEmission.FusedAggregateSelector, FoldTerminal.Parts },
        { TerminalEmission.FusedReduce, ReducingTerminal.Parts },
        { TerminalEmission.FusedToDictionary, ToDictionaryTerminal.Parts },
    };

    public static bool Chosen(bool layered, ChainPlan plan) =>
        (TerminalForms.ThrowsFromItsLoop(plan.Terminal.Kind) || TerminalForms.Keys(plan.Terminal.Kind))
        && TerminalForms.Argument(plan.Terminal.Kind) != TerminalArgumentForm.Equated
        && Walks(plan)
        && !(AccumulatorTypes.AreClosed(plan) && plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Range))
        && Rows.Contains((layered, AccumulatorTypes.AreClosed(plan), plan.Optimized));

    // Delegate links over an array or a list: what a reducing terminal is stepped over.
    public static bool Plain(ChainPlan plan) => Delegates(plan)
        && plan.Stages.All(stage => !OperatorTraits.Indexed(stage.Operator));

    // What a key is stepped over: an index link too, as no chain with one has a count the carrier would say.
    public static bool Delegates(ChainPlan plan) => plan.Collection is null
        && plan.Root is RootKind.Array or RootKind.List
        && plan.Stages.All(stage => stage.ArgumentKind == ArgumentKind.Delegate);

    private static bool Walks(ChainPlan plan) => plan.Collection is null
        ? !TerminalForms.OverInt(plan.Terminal.Kind)
            || plan.Stages.All(stage => stage.ArgumentKind is ArgumentKind.Delegate or ArgumentKind.Count)
        : plan.Stages.All(stage =>
            stage.ArgumentKind == ArgumentKind.Delegate && !OperatorTraits.Indexed(stage.Operator));

    public static CsType Of(CsType element) => Cs.Generic(Interface, element);

    public static CsType Type(ChainShape shape) => OverInt(shape) ? Cs.Type(Interface) : Of(Element(shape));

    public static CsExpression Counter(int stage) => Cs.Id(TerminalBuilder.Chain).Member(Index + stage);

    public static TypeBuilder<FileBuilder> Fields(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        type = SteppedCursor.All(shape).Aggregate(type, (fields, cursor) => cursor.Fields(fields, shape));
        foreach (var stage in Counted(shape))
        {
            type = type.Field(Cs.Type("int"), Index + stage).Internal().Initialize(Cs.Literal(-1)).End();
        }

        return SteppedParts.Fields(type, shape);
    }

    public static CsType EndType => Cs.Type(EndName);

    public static CsTypeDeclaration EndDeclaration(ChainShape walking) =>
        Marked(Cs.Document(Emitter.Version).Class(EndName).Modifier("file").Abstract(), walking)
            .End().Build().Types[0];

    private static TypeBuilder<FileBuilder> Marked(TypeBuilder<FileBuilder> type, ChainShape walking) =>
        SteppedCursor.Numbered(type.Field(Cs.Type("bool"), Ended).Internal().End(), walking);

    public static CsStatement[] Pulled(CsExpression part, CsExpression end, CsType element, string name) =>
    [
        Cs.Local(element, name, part.Member(Next).Call()),
        Cs.If(end.Member(Ended), Cs.Body(Cs.Break())),
    ];

    public static bool EndsInItsStep(ChainShape shape) => shape is { Stepped: true, Steps: true, Pulled: false };

    public static CsType StepType(ChainShape shape) =>
        Cs.Generic(StepName, TypeText.Parse(shape.SignatureText(shape.LevelStage + 1)));

    public static CsTypeDeclaration StepDeclaration(ChainShape walking) =>
        Marked(
            Cs.Document(Emitter.Version).Class(StepName).Modifier("file").Abstract().Generic("T")
                .Base(StepClass.Of("T")),
            walking)
            .End().Build().Types[0];

    public static CsExpression EndOf(CsExpression part, CsType? end = null)
    {
        var method = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe")).Member("As");
        var typed = method with { TypeArguments = new Values<CsType>([end ?? EndType]) };
        return typed.Call(part);
    }

    public static IEnumerable<CsStatement> Cleared(ChainShape shape, CsExpression chain) =>
    [
        Cs.Statement(Cs.Assign(chain.Member(Ended), Cs.Literal(false))),
        .. SteppedCursor.All(shape).SelectMany(cursor => cursor.Cleared(chain)),
        .. Counted(shape).Select(stage => Cs.Statement(Cs.Assign(chain.Member(Index + stage), Cs.Literal(-1)))),
        .. SteppedParts.Cleared(shape, chain),
    ];

    private static IEnumerable<int> Counted(ChainShape shape) => Enumerable.Range(0, shape.Plan.Stages.Length)
        .Where(stage => OperatorTraits.Indexed(shape.Plan.Stages[stage].Operator));

    public static CsTypeDeclaration Declaration(ChainShape shape)
    {
        var type = Cs.Document(Emitter.Version).Interface(Interface).Modifier("file");
        type = OverInt(shape) ? type : type.Generic(shape.SignatureText(shape.TerminalIndex));
        type = Measured(shape) ? type.Method(Cs.Type("int"), Sized).End() : type;
        return type.Method(Element(shape), Next).End()
            .Method(Cs.Type("void"), StepClass.Release).End()
            .End().Build().Types[0];
    }

    public static bool Declares(ChainShape shape) => OverInt(shape) || (!shape.Pulled && shape.Upstream is null);

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (!shape.Steps)
        {
            type = type.Method(Cs.Type("void"), StepClass.Release).Public()
                .Body([.. CarrierRelease.Statements(shape, NodeFactory.This())]).End();
        }

        type = Measured(shape)
            ? type.Method(Cs.Type("int"), Sized).Public().Body([.. Measuring(shape)]).End()
            : type;
        return type.Method(Element(shape), Next).Public().Body([.. Stepping(shape)]).End();
    }

    // A dictionary of a chain with a cheap count is made of that count, which the carrier reads from its source.
    private static bool Measured(ChainShape shape) =>
        TerminalForms.Keys(shape.Plan.Terminal.Kind) && CheapCount.Known(shape);

    private static IEnumerable<CsStatement> Measuring(ChainShape shape)
    {
        var chain = Cs.Id(TerminalBuilder.Chain);
        yield return Cs.Local(shape.Carrier, TerminalBuilder.Chain, NodeFactory.This());
        foreach (var statement in CarrierRelease.Walk(shape, chain, TerminalBuilder.LevelName))
        {
            yield return statement;
        }

        var source = TerminalBuilder.Holder(shape, 1).Member(ChainShape.SourceFieldName);
        var length = shape.Plan.Root == RootKind.Array ? "Length" : "Count";
        yield return Cs.Return(NodeFactory.NullForgiving(source).Member(length));
    }

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression source)
    {
        var type = Type(shape);
        var stepped = Cs.Id(Stepped);
        if (shape.TakesReturned)
        {
            foreach (var statement in ForeignList.Carried(source, type, Stepped, StandDown.Returned(shape)))
            {
                yield return statement;
            }
        }
        else if (EmptyArray.Applies(shape))
        {
            yield return Cs.Local(Cs.Nullable(type), Stepped, NodeFactory.As(type, source));
            yield return EmptyArray.Terminal(shape, stepped);
        }
        else
        {
            yield return Cs.Local(type, Stepped, NodeFactory.Cast(type, source));
        }

        var release = Cs.Statement(stepped.Member(StepClass.Release).Call());
        foreach (var argument in shape.CheckedArguments)
        {
            yield return ArgumentChecks.Rejected(argument.Name, release);
        }

        foreach (var statement in Looped(shape, stepped, release))
        {
            yield return statement;
        }
    }

    private static CsStatement[] Looped(ChainShape shape, CsExpression stepped, CsStatement release)
    {
        var parts = Terminals[shape.Emission!.Value](shape, TerminalExit.Of(shape));
        var pulled = Pulled(stepped, Cs.Id(End), Element(shape), Value);
        var loop = Cs.While(Cs.Literal(true), Cs.Body([.. pulled, .. parts.Element(Value)]));
        CsType? held = EndsInItsStep(shape) ? Cs.Generic(StepName, Element(shape)) : null;
        return
        [
            Cs.Var(End, EndOf(stepped, held)),
            .. parts.Before,
            Cs.Try(Cs.Body(loop), null, Cs.Body(release)),
            .. parts.After,
        ];
    }

    private static IEnumerable<CsStatement> Stepping(ChainShape shape)
    {
        var chain = Cs.Id(TerminalBuilder.Chain);
        yield return Cs.Local(shape.Carrier, TerminalBuilder.Chain, NodeFactory.This());
        foreach (var statement in CarrierRelease.Walk(shape, chain, TerminalBuilder.LevelName))
        {
            yield return statement;
        }

        CsExpression Holder(int level) => TerminalBuilder.Holder(shape, level);
        foreach (var statement in TerminalBuilder.Loaded(shape).Concat(CountState.Loaded(shape, Holder)))
        {
            yield return statement;
        }

        yield return DeadSkip.Source(
            shape, NodeFactory.NullForgiving(Holder(1).Member(ChainShape.SourceFieldName)));
        foreach (var statement in DeadSkip.Choosing(shape, Walked))
        {
            yield return statement;
        }

        yield return Cs.Statement(Cs.Assign(chain.Member(Ended), Cs.Literal(true)));
        yield return Nothing.Answered(Element(shape));
    }

    private static CsStatement[] Walked(ChainShape shape)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        body.Add(Handed(current));
        var root = SteppedCursor.Of(shape).Loop(shape, SkipTakeLoop.Left(shape), body);
        return [.. SkipTakeLoop.Passing(shape), .. shape.Wraps ? SteppedParts.Over(shape, root) : root];
    }

    public static CsStatement Handed(string value) => Cs.Return(Cs.Id(value));

    private static CsType Element(ChainShape shape) => TypeText.Parse(
        OverInt(shape) ? shape.ElementText(shape.TerminalIndex) : shape.SignatureText(shape.TerminalIndex));

    private static bool OverInt(ChainShape shape) => TerminalForms.OverInt(shape.Plan.Terminal.Kind);
}
