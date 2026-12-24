using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Window bounds folded from the counts by the reference's int tests, which wrap: unchecked for any consumer setting.
internal static class WindowBounds
{
    public const string Min = CountState.Lower;
    public const string Max = CountState.Upper;

    private const string ClassName = "WindowBounds";
    private const string Count = "count";
    private const string First = "first";
    private const string Last = "last";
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

        if (group.Links.Any(link => shape.Plan.Stages[link].Operator == OperatorKind.Take
            && CountState.Narrows(shape, link)))
        {
            type = Take(type, measured);
        }

        yield return type.End().Build().Types[0];
    }

    public static bool Measured(ChainShape shape) =>
        shape.Plan.Root == RootKind.Array && shape.WindowGroup is not null && !shape.Counted(0);

    public static CsStatement EmptyTake(ChainShape shape, int stage, string argument) => Cs.If(
        Nothing(argument),
        Cs.Body(Cs.Return(EmptyArray.Result(shape, stage))));

    public static CsExpression Narrow(
        ChainShape shape,
        int stage,
        (CsExpression Lower, CsExpression Upper, CsExpression Count) held,
        CsExpression length)
    {
        var op = shape.Plan.Stages[stage].Operator;
        CsExpression[] bounds = op == OperatorKind.Skip
            ? [NodeFactory.Ref(held.Lower), held.Upper, held.Count]
            : [held.Lower, NodeFactory.Ref(held.Upper), held.Count];
        CsExpression[] arguments = Measured(shape) ? [length, .. bounds] : bounds;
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
                Cs.If(Nothing(Count), Cs.Body(Cs.Return(Cs.Literal(true)))),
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
            ? method.Parameter(Cs.Type("int"), Length)
            : method;
    }

    private static CsStatement[] Cutting(bool measured, bool keeps)
    {
        if (!measured)
        {
            return [];
        }

        var past = Cs.Binary(CsOperator.GreaterThanOrEqual, Cs.Id(Count), Cs.Id(Length));
        var bare = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.Equal, Cs.Id(Min), Cs.Literal(0)),
            Cs.Binary(CsOperator.Equal, Cs.Id(Max), Cs.Literal(int.MaxValue)));
        return [Cs.If(Cs.Binary(CsOperator.AndAlso, bare, past), Cs.Body(Cs.Return(Cs.Literal(keeps))))];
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
                Cs.If(Nothing(Count), Cs.Body(Cs.Return(Cs.Literal(false)))),
                .. Cutting(measured, true),
                Cs.Var(Last, NodeFactory.Unchecked(sum)),
                Cs.If(inside, Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Max), last)))),
                Cs.Return(Cs.Literal(true)),
            ])
            .End();
    }

    public static CsExpression Nothing(string count) =>
        Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(count), Cs.Literal(0));
}
