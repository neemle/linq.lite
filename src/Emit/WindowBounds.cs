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
    private const string Bare = "bare";
    private const string Length = "length";

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (shape.WindowGroup is not { } group)
        {
            yield break;
        }

        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static();
        var measured = Measured(shape);
        if (group.Links.Any(link => shape.Plan.Stages[link].Operator == OperatorKind.Skip))
        {
            type = Skip(type, measured);
        }

        if (group.Links.Any(link => shape.Plan.Stages[link].Operator == OperatorKind.Take))
        {
            type = Take(type, measured);
        }

        yield return type.End().Build().Types[0];
    }

    public static bool Measured(ChainShape shape) =>
        shape.Plan.Root == RootKind.Array && shape.WindowGroup is not null && !shape.Counted(0);

    public static IEnumerable<CsStatement> Fold(
        ChainShape shape,
        IEnumerable<int> links,
        Func<int, CsExpression> held,
        CsExpression length)
    {
        yield return Cs.Var(Min, Cs.Literal(0));
        yield return Cs.Var(Max, Cs.Literal(int.MaxValue));
        if (Measured(shape))
        {
            yield return Cs.Var(Bare, Cs.Literal(true));
        }

        foreach (var link in links)
        {
            var narrowed = Narrow(shape, link, held(link), length);
            yield return shape.Tests(link)
                ? Emptied(narrowed, Cs.Id(Min), Cs.Id(Max), Cs.Literal(int.MaxValue), Cs.Literal(int.MaxValue))
                : Cs.Statement(narrowed);
        }
    }

    // A Skip past the last element: bounds no element is within.
    public static CsStatement Emptied(
        CsExpression narrowed,
        CsExpression lower,
        CsExpression upper,
        CsExpression first,
        CsExpression last) => Cs.If(
        Cs.Unary(CsOperator.Not, narrowed),
        Cs.Body(Cs.Statement(Cs.Assign(lower, first)), Cs.Statement(Cs.Assign(upper, last))));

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
        var source = CarrierRelease.Holder(owner, chain, 1, "level").Member(ChainShape.SourceFieldName);
        var length = NodeFactory.NullForgiving(source).Member("Length");
        var group = shape.GroupOf(stage);
        var earlier = group.Links.Where(link => link < stage);
        var folded = group.Window
            ? Fold(shape, earlier, Held, length)
            : SkipTakeBounds.Fold(shape, group, earlier, Held);
        foreach (var statement in folded)
        {
            yield return statement;
        }

        var held = group.Window
            ? Narrow(shape, stage, Cs.Id(argument), length)
            : SkipTakeBounds.Kept(shape, group, stage, argument);
        var empty = Cs.Unary(CsOperator.Not, held);
        yield return Cs.If(
            shape.SizeOptimised.Open.Contains(stage)
                ? Cs.Binary(CsOperator.AndAlso, empty, Cs.Unary(CsOperator.Not, StandDown.On))
                : empty,
            Cs.Body(released));
    }

    private static CsExpression Narrow(ChainShape shape, int stage, CsExpression count, CsExpression length)
    {
        var op = shape.Plan.Stages[stage].Operator;
        var min = Cs.Id(Min);
        var max = Cs.Id(Max);
        CsExpression[] bounds = op == OperatorKind.Skip
            ? [NodeFactory.Ref(min), max, count]
            : [min, NodeFactory.Ref(max), count];
        CsExpression[] arguments = Measured(shape) ? [NodeFactory.Ref(Cs.Id(Bare)), length, .. bounds] : bounds;
        return Cs.Id(ClassName).Member(op.ToString()).Call(arguments);
    }

    private static TypeBuilder<FileBuilder> Skip(TypeBuilder<FileBuilder> type, bool measured)
    {
        var first = Cs.Id(First);
        var sum = Cs.Binary(CsOperator.Add, Cs.Id(Min), Cs.Id(Count));
        var past = Cs.Binary(CsOperator.GreaterThan, NodeFactory.Unsigned(first), NodeFactory.Unsigned(Cs.Id(Max)));
        return Declared(type, nameof(OperatorKind.Skip), measured)
            .Parameter(Cs.Type("int"), Min, "ref")
            .Parameter(Cs.Type("int"), Max)
            .Parameter(Cs.Type("int"), Count)
            .Body(
            [
                Cs.If(Nothing(), Cs.Body(Cs.Return(Cs.Literal(true)))),
                .. Cutting(measured, false),
                Cs.Var(First, NodeFactory.Unchecked(sum)),
                Cs.If(past, Cs.Body(Cs.Return(Cs.Literal(false)))),
                Cs.Statement(Cs.Assign(Cs.Id(Min), first)),
                Cs.Return(Cs.Literal(true)),
            ])
            .End();
    }

    private static MethodBuilder<TypeBuilder<FileBuilder>> Declared(
        TypeBuilder<FileBuilder> type,
        string name,
        bool measured)
    {
        var method = type.Method(Cs.Type("bool"), name).Public().Static().Attribute(SiteBuilder.Inlined());
        return measured
            ? method.Parameter(Cs.Type("bool"), Bare, "ref").Parameter(Cs.Type("int"), Length)
            : method;
    }

    private static CsStatement[] Cutting(bool measured, bool keeps)
    {
        if (!measured)
        {
            return [];
        }

        var past = Cs.Binary(CsOperator.GreaterThanOrEqual, Cs.Id(Count), Cs.Id(Length));
        return
        [
            Cs.If(Cs.Id(Bare), Cs.Body(
                Cs.If(past, Cs.Body(Cs.Return(Cs.Literal(keeps)))),
                Cs.Statement(Cs.Assign(Cs.Id(Bare), Cs.Literal(false))))),
        ];
    }

    private static TypeBuilder<FileBuilder> Take(TypeBuilder<FileBuilder> type, bool measured)
    {
        var last = Cs.Id(Last);
        var sum = Cs.Binary(
            CsOperator.Subtract,
            Cs.Binary(CsOperator.Add, Cs.Id(Min), Cs.Id(Count)),
            Cs.Literal(1));
        var inside = Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(last), NodeFactory.Unsigned(Cs.Id(Max)));
        return Declared(type, nameof(OperatorKind.Take), measured)
            .Parameter(Cs.Type("int"), Min)
            .Parameter(Cs.Type("int"), Max, "ref")
            .Parameter(Cs.Type("int"), Count)
            .Body(
            [
                Cs.If(Nothing(), Cs.Body(Cs.Return(Cs.Literal(false)))),
                .. Cutting(measured, true),
                Cs.Var(Last, NodeFactory.Unchecked(sum)),
                Cs.If(inside, Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Max), last)))),
                Cs.Return(Cs.Literal(true)),
            ])
            .End();
    }

    private static CsExpression Nothing() => Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(Count), Cs.Literal(0));
}
