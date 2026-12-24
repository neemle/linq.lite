using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The call of a generated root: System.Linq's checks and its empty array, then the carrier that holds the root.
internal static class RootBuilder
{
    private const string Count = "count";

    public static string Name(ChainShape shape) => shape.Plan.Root.ToString();

    public static TypeBuilder<FileBuilder> AddSiteTo(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int site,
        Location location,
        CsExpression slot)
    {
        var first = Cs.Id(First(shape));
        var count = Cs.Id(Count);
        return Signature(type, shape, Name(shape) + "_" + site)
            .Attribute(LocationAttribute.Usage(location))
            .Attribute(SiteBuilder.Inlined())
            .Body(
                StandDown.Root(shape, [first, count]),
                Rejected(shape),
                Cs.If(
                    Cs.Binary(CsOperator.Equal, count, Cs.Literal(0)),
                    Cs.Body(Cs.Return(EmptyArray.Result(shape, -1)))),
                Cs.Return(Cs.Id(Name(shape)).Call(first, count, slot)))
            .End();
    }

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (!shape.OverGenerated)
        {
            return type;
        }

        var root = shape.RootLevel;
        var chain = Cs.Id(TerminalBuilder.Chain);
        var held = NodeFactory.New(shape.Root, Cs.Id(First(shape)), Bound(shape));
        return Signature(type, shape, Name(shape))
            .Parameter(Cs.Nullable(root.Carrier), ChainShape.SlotName, "ref")
            .Body(
            [
                .. StageBuilder.Acquire(root),
                Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), held)),
                Cs.Return(chain),
            ])
            .End();
    }

    private static string First(ChainShape shape) => shape.Plan.Root == RootKind.Range ? "start" : "element";

    private static CsExpression Bound(ChainShape shape) => shape.Plan.Root == RootKind.Range
        ? NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, Cs.Id(First(shape)), Cs.Id(Count)))
        : Cs.Id(Count);

    private static MethodBuilder<TypeBuilder<FileBuilder>> Signature(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name) =>
        type.Method(shape.SignatureSequence(0), name).Public().Static()
            .Parameter(TypeText.Parse(shape.SignatureText(0)), First(shape))
            .Parameter(Cs.Int, Count);

    private static CsStatement Rejected(ChainShape shape)
    {
        var negative = Cs.Binary(CsOperator.LessThan, Cs.Id(Count), Cs.Literal(0));
        var outside = shape.Plan.Root == RootKind.Range
            ? Cs.Binary(CsOperator.OrElse, negative, PastTheLast(Cs.Id(First(shape))))
            : negative;
        var thrown = NodeFactory.New(Cs.Type("ArgumentOutOfRangeException"), Cs.Literal(Count));
        return Cs.If(outside, Cs.Body(Cs.Throw(thrown)));
    }

    private static CsExpression PastTheLast(CsExpression start)
    {
        var end = Cs.Binary(CsOperator.Add, NodeFactory.Cast(Cs.Type("long"), start), Cs.Id(Count));
        var last = Cs.Binary(CsOperator.Subtract, end, Cs.Literal(1));
        return Cs.Binary(CsOperator.GreaterThan, last, Cs.Literal(int.MaxValue));
    }
}
