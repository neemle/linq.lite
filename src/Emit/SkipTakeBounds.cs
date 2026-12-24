using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The first and last index of a skip-take, in long: the reference nests a second iterator where an int would wrap.
internal static class SkipTakeBounds
{
    public const string Lower = "lower";
    public const string Upper = "upper";

    private const string ClassName = "SkipTakeBounds";
    private const string Count = "count";
    private const string First = "first";
    private const string Last = "last";

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (!shape.WalksSkipTake)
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

    public static IEnumerable<CsStatement> Fold(ChainShape shape, int stages, System.Func<int, CsExpression> held)
    {
        yield return Cs.Var(Lower, Cs.Literal(0L));
        yield return Cs.Var(Upper, Cs.Literal(long.MaxValue));
        foreach (var stage in Enumerable.Range(0, stages).Where(shape.Counted))
        {
            yield return Cs.Statement(Narrow(shape, stage, held(stage)));
        }
    }

    public static CsExpression Kept(ChainShape shape, int stage, string argument) =>
        Narrow(shape, stage, Cs.Id(argument));

    private static CsExpression Narrow(ChainShape shape, int stage, CsExpression count)
    {
        var op = shape.Plan.Stages[stage].Operator;
        var lower = Cs.Id(Lower);
        var upper = Cs.Id(Upper);
        CsExpression[] arguments = op == OperatorKind.Skip
            ? [NodeFactory.Ref(lower), upper, count]
            : [lower, NodeFactory.Ref(upper), count];
        return Cs.Id(ClassName).Member(op.ToString()).Call(arguments);
    }

    private static TypeBuilder<FileBuilder> Skip(TypeBuilder<FileBuilder> type)
    {
        var lower = Cs.Id(Lower);
        var count = Cs.Id(Count);
        var first = Cs.Id(First);
        var none = Cs.Binary(CsOperator.LessThanOrEqual, count, Cs.Literal(0));
        var past = Cs.Binary(CsOperator.GreaterThan, first, Cs.Id(Upper));
        return type.Method(Cs.Type("bool"), nameof(OperatorKind.Skip)).Public().Static()
            .Attribute(SiteBuilder.Inlined())
            .Parameter(Cs.Type("long"), Lower, "ref")
            .Parameter(Cs.Type("long"), Upper)
            .Parameter(Cs.Type("int"), Count)
            .Body(
            [
                Cs.If(none, Cs.Body(Cs.Return(Cs.Literal(true)))),
                Cs.Var(First, Cs.Binary(CsOperator.Add, lower, count)),
                Cs.If(past, Cs.Body(Cs.Return(Cs.Literal(false)))),
                Cs.Statement(Cs.Assign(lower, first)),
                Cs.Return(Cs.Literal(true)),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> Take(TypeBuilder<FileBuilder> type)
    {
        var upper = Cs.Id(Upper);
        var last = Cs.Id(Last);
        var sum = Cs.Binary(CsOperator.Add, Cs.Id(Lower), Cs.Id(Count));
        return type.Method(Cs.Type("void"), nameof(OperatorKind.Take)).Public().Static()
            .Attribute(SiteBuilder.Inlined())
            .Parameter(Cs.Type("long"), Lower)
            .Parameter(Cs.Type("long"), Upper, "ref")
            .Parameter(Cs.Type("int"), Count)
            .Body(
            [
                Cs.Var(Last, Cs.Binary(CsOperator.Subtract, sum, Cs.Literal(1))),
                Cs.If(Cs.Binary(CsOperator.LessThan, last, upper), Cs.Body(Cs.Statement(Cs.Assign(upper, last)))),
            ])
            .End();
    }
}
