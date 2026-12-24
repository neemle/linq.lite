using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The carrier hands the interceptor one element, its end in a field: a local by reference keeps a frame (LINQ-354).
internal static class SteppedForm
{
    private const string ClassName = "Stepped";
    private const string Next = "Next";
    private const string Value = "value";
    internal const string Stepped = "stepped";
    private const string Ended = "Ended";
    internal const string Sized = "Sized";

    private static readonly HashSet<(bool Layered, bool Closed, bool Optimized)> Rows =
        [(true, false, true), (true, false, false), (true, true, false)];

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, TerminalExit, TerminalParts>>
        Terminals = new()
    {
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
        (TerminalForms.OwnFrame(plan.Terminal.Kind) || TerminalForms.Keys(plan.Terminal.Kind))
        && TerminalForms.Argument(plan.Terminal.Kind) != TerminalArgumentForm.Equated
        && Walks(plan)
        && Rows.Contains((layered, AccumulatorTypes.AreClosed(plan), plan.Optimized));

    public static bool Walks(ChainPlan plan) => plan.Stages.All(stage =>
        stage.ArgumentKind == ArgumentKind.Delegate && !OperatorTraits.Indexed(stage.Operator));

    public static CsType Type(ChainShape shape) => Cs.Generic(ClassName, Element(shape));

    public static CsTypeDeclaration Declaration(ChainShape shape)
    {
        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Abstract()
            .Generic(shape.SignatureText(shape.TerminalIndex));
        type = shape.Steps
            ? type.Base(StepClass.Type(shape))
            : type.Method(Cs.Type("void"), StepClass.Release).Public().Abstract().End();
        type = Measured(shape) ? type.Method(Cs.Type("int"), Sized).Public().Abstract().End() : type;
        return type.Field(Cs.Type("bool"), Ended).Internal().End()
            .Method(Element(shape), Next).Public().Abstract().End()
            .End().Build().Types[0];
    }

    public static CsStatement[] Cleared(ChainShape shape, CsExpression chain) =>
    [
        .. SteppedCursor.Of(shape).Cleared(chain),
        Cs.Statement(Cs.Assign(chain.Member(Ended), Cs.Literal(false))),
    ];

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (!shape.Steps)
        {
            type = type.Method(Cs.Type("void"), StepClass.Release).Public().Override()
                .Body([.. CarrierRelease.Statements(shape, NodeFactory.This())]).End();
        }

        type = Measured(shape)
            ? type.Method(Cs.Type("int"), Sized).Public().Override().Body([.. Measuring(shape)]).End()
            : type;
        return type.Method(Element(shape), Next).Public().Override()
            .Body([.. Stepping(shape)]).End();
    }

    // A dictionary of a chain with a cheap count is made of that count, which the carrier reads from its source.
    private static bool Measured(ChainShape shape) =>
        TerminalForms.Keys(shape.Plan.Terminal.Kind) && shape.State is { CheapCount: true };

    private static IEnumerable<CsStatement> Measuring(ChainShape shape)
    {
        var chain = Cs.Id(TerminalBuilder.Chain);
        yield return Cs.Local(shape.Carrier, TerminalBuilder.Chain, NodeFactory.This());
        foreach (var statement in CarrierRelease.Walk(shape, chain, TerminalBuilder.LevelName))
        {
            yield return statement;
        }

        var source = TerminalBuilder.Holder(shape, 1).Member(ChainShape.SourceFieldName);
        var length = shape.Plan.Root == RootKind.List ? "Count" : "Length";
        yield return Cs.Return(NodeFactory.NullForgiving(source).Member(length));
    }

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression source)
    {
        var type = Type(shape);
        var stepped = Cs.Id(Stepped);
        if (EmptyArray.Applies(shape))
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
        var loop = Cs.While(
            Cs.Literal(true),
            Cs.Body(
            [
                Cs.Local(Element(shape), Value, stepped.Member(Next).Call()),
                Cs.If(stepped.Member(Ended), Cs.Body(Cs.Break())),
                .. parts.Element(Value),
            ]));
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

        foreach (var statement in TerminalBuilder.Loaded(shape))
        {
            yield return statement;
        }

        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Return(Cs.Id(current)));
        foreach (var statement in SteppedCursor.Of(shape).Loop(shape, TerminalBuilder.Holder(shape, 1), body))
        {
            yield return statement;
        }

        yield return Cs.Statement(Cs.Assign(chain.Member(Ended), Cs.Literal(true)));
        yield return Cs.Return(NodeFactory.NullForgiving(NodeFactory.Default()));
    }

    private static CsType Element(ChainShape shape) => TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
}
