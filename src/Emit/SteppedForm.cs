using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The carrier hands the interceptor one element: an open accumulator, and any lambda terminal of unoptimised code.
internal static class SteppedForm
{
    private const string Interface = "IStepped";
    public const string Next = "Next";
    private const string Value = "value";
    private const string Stepped = "stepped";
    private const string Index = "_index";
    private const string Counting = "_counting";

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
    };

    public static bool Chosen(bool layered, ChainPlan plan) =>
        TerminalForms.ThrowsFromItsLoop(plan.Terminal.Kind)
        && Walks(plan)
        && Rows.Contains((layered, AccumulatorTypes.AreClosed(plan), plan.Optimized));

    public static bool Walks(ChainPlan plan) =>
        plan.Stages.All(stage => stage.ArgumentKind is ArgumentKind.Delegate or ArgumentKind.Count);

    public static CsType Of(CsType element) => Cs.Generic(Interface, element);

    public static CsType Type(ChainShape shape) => OverInt(shape) ? Cs.Type(Interface) : Of(Element(shape));

    public static CsExpression Counter(int stage) => Cs.Id(TerminalBuilder.Chain).Member(Index + stage);

    public static TypeBuilder<FileBuilder> Fields(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        foreach (var cursor in SteppedCursor.All(shape))
        {
            type = cursor.Fields(type, shape);
        }

        foreach (var counter in SkipTakeLoop.Fields(shape))
        {
            type = type.Field(Cs.Type("int"), counter).Internal().End();
        }

        if (shape.SkipTakeGroups.Any())
        {
            type = type.Field(Cs.Type("bool"), Counting).Internal().End();
        }

        foreach (var stage in Counted(shape))
        {
            type = type.Field(Cs.Type("int"), Index + stage).Internal().Initialize(Cs.Literal(-1)).End();
        }

        return type;
    }

    public static IEnumerable<CsStatement> Cleared(ChainShape shape, CsExpression chain) =>
    [
        .. SteppedCursor.All(shape).SelectMany(cursor => cursor.Cleared(chain)),
        .. shape.SkipTakeGroups.Any()
            ? new[] { Cs.Statement(Cs.Assign(chain.Member(Counting), Cs.Literal(false))) }
            : [],
        .. Counted(shape).Select(stage => Cs.Statement(Cs.Assign(chain.Member(Index + stage), Cs.Literal(-1)))),
    ];

    private static IEnumerable<int> Counted(ChainShape shape) => Enumerable.Range(0, shape.Plan.Stages.Length)
        .Where(stage => OperatorTraits.Indexed(shape.Plan.Stages[stage].Operator));

    public static CsTypeDeclaration Declaration(ChainShape shape)
    {
        var type = Cs.Document(Emitter.Version).Interface(Interface).Modifier("file");
        type = OverInt(shape) ? type : type.Generic(shape.SignatureText(shape.TerminalIndex));
        return type.Method(Cs.Type("bool"), Next).Parameter(Element(shape), Value, "out").End()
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

        return type.Method(Cs.Type("bool"), Next).Public()
            .Parameter(Element(shape), Value, "out")
            .Body([.. Stepping(shape)]).End();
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
        var value = NodeFactory.Out(NodeFactory.Declaration(Element(shape), Value));
        var loop = Cs.While(stepped.Member(Next).Call(value), Cs.Body(parts.Element(Value)));
        return [.. parts.Before, Cs.Try(Cs.Body(loop), null, Cs.Body(release)), .. parts.After];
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
        var source = NodeFactory.NullForgiving(Holder(1).Member(ChainShape.SourceFieldName));
        yield return DeadSkip.Source(shape, source);
        foreach (var statement in TerminalBuilder.Loaded(shape).Concat(CountState.Loaded(shape, Holder)))
        {
            yield return statement;
        }

        foreach (var statement in DeadSkip.Choosing(shape, Walked))
        {
            yield return statement;
        }

        yield return Cs.Statement(Cs.Assign(Cs.Id(Value), NodeFactory.NullForgiving(NodeFactory.Default())));
        yield return Cs.Return(Cs.Literal(false));
    }

    private static IEnumerable<CsStatement> Walked(ChainShape shape)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(Cs.Assign(Cs.Id(Value), Cs.Id(current))));
        body.Add(Cs.Return(Cs.Literal(true)));
        var walk = SteppedCursor.Of(shape).Loop(shape, SkipTakeLoop.Left(shape), body);
        CsStatement[] counters = [.. SkipTakeLoop.Counters(shape)];
        if (counters.Length == 0)
        {
            return walk;
        }

        var counting = Cs.Id(TerminalBuilder.Chain).Member(Counting);
        var set = Cs.Statement(Cs.Assign(counting, Cs.Literal(true)));
        return [Cs.If(Cs.Unary(CsOperator.Not, counting), Cs.Body([.. counters, set])), .. walk];
    }

    private static CsType Element(ChainShape shape) => TypeText.Parse(
        OverInt(shape) ? shape.ElementText(shape.TerminalIndex) : shape.SignatureText(shape.TerminalIndex));

    private static bool OverInt(ChainShape shape) => TerminalForms.OverInt(shape.Plan.Terminal.Kind);
}
