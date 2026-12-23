using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Window bounds folded from the counts by the reference's int tests, which wrap: unchecked for any consumer setting.
internal static class WindowBounds
{
    public const string Min = "lower";
    public const string Max = "upper";

    private const string ClassName = "WindowBounds";
    private const string Count = "count";
    private const string First = "first";
    private const string Last = "last";

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (!shape.HasCounts)
        {
            yield break;
        }

        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static();
        if (shape.Plan.Stages.Any(stage => stage.Operator == OperatorKind.Skip))
        {
            type = Skip(type);
        }

        if (shape.Plan.Stages.Any(stage => stage.Operator == OperatorKind.Take))
        {
            type = Take(type);
        }

        yield return type.End().Build().Types[0];
    }

    public static IEnumerable<CsStatement> Fold(ChainShape shape, int stages, Func<int, CsExpression> held)
    {
        yield return Cs.Var(Min, Cs.Literal(0));
        yield return Cs.Var(Max, Cs.Literal(int.MaxValue));
        for (var stage = 0; stage < stages; stage++)
        {
            yield return Cs.Statement(Narrow(shape, stage, held(stage)));
        }
    }

    public static CsStatement EmptyTake(ChainShape shape, int stage, string argument) => Cs.If(
        Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(argument), Cs.Literal(0)),
        Cs.Body(Cs.Return(EmptyArray.Result(shape, stage))));

    public static IEnumerable<CsStatement> Collapsing(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain)
    {
        CsStatement[] released =
            [.. CarrierRelease.Statements(owner, chain), Cs.Return(EmptyArray.Result(shape, stage))];
        if (shape.Plan.Stages[stage].Operator == OperatorKind.Take)
        {
            var none = Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(argument), Cs.Literal(0));
            yield return Cs.If(none, Cs.Body(released));
            yield break;
        }

        foreach (var statement in CarrierRelease.Walk(owner, chain, "level"))
        {
            yield return statement;
        }

        CsExpression Held(int prior) => CarrierRelease
            .Holder(owner, chain, owner.HolderLevel(prior), "level")
            .Member(owner.Field(prior));
        foreach (var statement in Fold(shape, stage, Held))
        {
            yield return statement;
        }

        var held = Narrow(shape, stage, Cs.Id(argument));
        yield return Cs.If(Cs.Unary(CsOperator.Not, held), Cs.Body(released));
    }

    private static CsExpression Narrow(ChainShape shape, int stage, CsExpression count)
    {
        var type = Cs.Id(ClassName);
        var min = Cs.Id(Min);
        var max = Cs.Id(Max);
        return shape.Plan.Stages[stage].Operator == OperatorKind.Skip
            ? type.Member(nameof(OperatorKind.Skip)).Call(NodeFactory.Ref(min), max, count)
            : type.Member(nameof(OperatorKind.Take)).Call(min, NodeFactory.Ref(max), count);
    }

    private static TypeBuilder<FileBuilder> Skip(TypeBuilder<FileBuilder> type)
    {
        var first = Cs.Id(First);
        var sum = Cs.Binary(CsOperator.Add, Cs.Id(Min), Cs.Id(Count));
        var past = Cs.Binary(CsOperator.GreaterThan, Unsigned(first), Unsigned(Cs.Id(Max)));
        return type.Method(Cs.Type("bool"), nameof(OperatorKind.Skip)).Public().Static()
            .Attribute(SiteBuilder.Inlined())
            .Parameter(Cs.Type("int"), Min, "ref")
            .Parameter(Cs.Type("int"), Max)
            .Parameter(Cs.Type("int"), Count)
            .Body(
                Cs.If(Nothing(), Cs.Body(Cs.Return(Cs.Literal(true)))),
                Cs.Var(First, NodeFactory.Unchecked(sum)),
                Cs.If(past, Cs.Body(Cs.Return(Cs.Literal(false)))),
                Cs.Statement(Cs.Assign(Cs.Id(Min), first)),
                Cs.Return(Cs.Literal(true)))
            .End();
    }

    private static TypeBuilder<FileBuilder> Take(TypeBuilder<FileBuilder> type)
    {
        var last = Cs.Id(Last);
        var sum = Cs.Binary(
            CsOperator.Subtract,
            Cs.Binary(CsOperator.Add, Cs.Id(Min), Cs.Id(Count)),
            Cs.Literal(1));
        var inside = Cs.Binary(CsOperator.LessThan, Unsigned(last), Unsigned(Cs.Id(Max)));
        return type.Method(Cs.Type("bool"), nameof(OperatorKind.Take)).Public().Static()
            .Attribute(SiteBuilder.Inlined())
            .Parameter(Cs.Type("int"), Min)
            .Parameter(Cs.Type("int"), Max, "ref")
            .Parameter(Cs.Type("int"), Count)
            .Body(
                Cs.If(Nothing(), Cs.Body(Cs.Return(Cs.Literal(false)))),
                Cs.Var(Last, NodeFactory.Unchecked(sum)),
                Cs.If(inside, Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Max), last)))),
                Cs.Return(Cs.Literal(true)))
            .End();
    }

    private static CsExpression Nothing() => Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(Count), Cs.Literal(0));

    private static CsExpression Unsigned(CsExpression value) => NodeFactory.Cast(Cs.Type("uint"), value);
}
