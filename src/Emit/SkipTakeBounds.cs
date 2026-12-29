using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The first and last index of a skip-take, in long: the reference nests a second iterator where an int would wrap.
internal static class SkipTakeBounds
{
    public const string Lower = CountState.Lower;
    public const string Upper = CountState.Upper;
    public const string Near = "near";

    private const string ClassName = "SkipTakeBounds";
    private const string Count = "count";
    private const string First = "first";
    private const string Last = "last";

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        var compact = shape.SizeOptimised.Terminal?.Choices!.Forms.SelectMany(form => form.Groups) ?? [];
        var groups = shape.Uniform
            ? shape.Groups
            : shape.Plans.SelectMany(EmptyOperand.Arms).SelectMany(plan => plan.SkipTakeGroups);
        var links = groups.Concat(compact.Where(group => !group.Window)).SelectMany(group => group.Links)
            .Where(link => shape.AsWritten || CountState.Narrows(shape, link)).ToList();
        if (links.Count == 0)
        {
            yield break;
        }

        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static();
        if (links.Any(link => shape.Cuts(link, OperatorKind.Skip)))
        {
            type = Skip(type);
        }

        if (links.Any(link => shape.Cuts(link, OperatorKind.Take)))
        {
            type = Take(type);
        }

        yield return type.End().Build().Types[0];
    }

    public static CsExpression Narrow(
        ChainShape shape,
        int stage,
        (CsExpression Lower, CsExpression Upper, CsExpression Count) held)
    {
        var op = shape.Plan.Stages[stage].Operator;
        CsExpression[] arguments = op == OperatorKind.Skip
            ? [NodeFactory.Ref(held.Lower), held.Upper, held.Count]
            : [held.Lower, NodeFactory.Ref(held.Upper), held.Count];
        return Cs.Id(ClassName).Member(op.ToString()).Call(arguments);
    }

    public static IEnumerable<CsStatement> Fold(
        ChainShape shape,
        PartitionGroup group,
        IEnumerable<int> links,
        System.Func<int, CsExpression> held,
        bool nested = false)
    {
        yield return Cs.Local(Cs.Type("long"), group.Named(Lower), Cs.Literal(0L));
        yield return Cs.Local(Cs.Type("long"), group.Named(Upper), Cs.Literal(long.MaxValue));
        if (nested)
        {
            yield return Cs.Local(Cs.Type("long"), Near, Cs.Literal(0L));
        }

        foreach (var link in links)
        {
            foreach (var (op, count) in RangeBounds.Steps(shape, link, held(link)))
            {
                yield return Narrowed(shape, group, link, op, count);
                if (nested && op == OperatorKind.Skip)
                {
                    yield return Nearest(group);
                }
            }
        }
    }

    private static CsStatement Narrowed(
        ChainShape shape,
        PartitionGroup group,
        int link,
        OperatorKind op,
        CsExpression count)
    {
        var narrowed = Narrow(group, op, count);
        return op == OperatorKind.Skip && shape.Tests(link)
            ? WindowBounds.Emptied(
                narrowed,
                Cs.Id(group.Named(Lower)),
                Cs.Id(group.Named(Upper)),
                Cs.Literal(1L),
                Cs.Literal(0L))
            : Cs.Statement(narrowed);
    }

    private static CsStatement Nearest(PartitionGroup group)
    {
        var lower = Cs.Id(group.Named(Lower));
        return Cs.If(
            Cs.Binary(CsOperator.LessThanOrEqual, lower, Cs.Literal(int.MaxValue)),
            Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Near), lower))));
    }

    public static CsExpression Narrow(PartitionGroup group, OperatorKind op, CsExpression count) =>
        Narrow((Cs.Id(group.Named(Lower)), Cs.Id(group.Named(Upper))), op, count);

    public static CsExpression Narrow(
        (CsExpression Lower, CsExpression Upper) held,
        OperatorKind op,
        CsExpression count)
    {
        CsExpression[] arguments = op == OperatorKind.Skip
            ? [NodeFactory.Ref(held.Lower), held.Upper, count]
            : [held.Lower, NodeFactory.Ref(held.Upper), count];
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
                Cs.Local(Cs.Type("long"), First, Arithmetic.Sum(lower, count)),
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
        var sum = Arithmetic.Sum(Cs.Id(Lower), Cs.Id(Count));
        return type.Method(Cs.Type("void"), nameof(OperatorKind.Take)).Public().Static()
            .Attribute(SiteBuilder.Inlined())
            .Parameter(Cs.Type("long"), Lower)
            .Parameter(Cs.Type("long"), Upper, "ref")
            .Parameter(Cs.Type("int"), Count)
            .Body(
            [
                Cs.Local(Cs.Type("long"), Last, Arithmetic.Difference(sum, Cs.Literal(1))),
                Cs.If(Cs.Binary(CsOperator.LessThan, last, upper), Cs.Body(Cs.Statement(Cs.Assign(upper, last)))),
            ])
            .End();
    }
}
