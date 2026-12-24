using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The call of a generated root: System.Linq's checks and its empty array, then the carrier that holds the root.
internal static class RootBuilder
{
    private const string Count = "count";
    private const string First = "start";

    public static string Name(ChainShape shape) => shape.Plan.Root.ToString();

    public static TypeBuilder<FileBuilder> AddSiteTo(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int site,
        Location location,
        CsExpression slot) => Signature(type, Name(shape) + "_" + site)
        .Attribute(LocationAttribute.Usage(location))
        .Attribute(SiteBuilder.Inlined())
        .Body(
            StandDown.Root(shape, [Cs.Id(First), Cs.Id(Count)]),
            Rejected(),
            Cs.If(
                Cs.Binary(CsOperator.Equal, Cs.Id(Count), Cs.Literal(0)),
                Cs.Body(Cs.Return(EmptyArray.Result(shape, -1)))),
            Cs.Return(Cs.Id(Name(shape)).Call(Cs.Id(First), Cs.Id(Count), slot)))
        .End();

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (!shape.OverGenerated)
        {
            return type;
        }

        var root = shape.RootLevel;
        var end = NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, Cs.Id(First), Cs.Id(Count)));
        var chain = Cs.Id(TerminalBuilder.Chain);
        var held = NodeFactory.New(shape.Root, Cs.Id(First), end);
        return Signature(type, Name(shape))
            .Parameter(Cs.Nullable(root.Carrier), ChainShape.SlotName, "ref")
            .Body(
            [
                .. StageBuilder.Acquire(root),
                Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), held)),
                Cs.Return(chain),
            ])
            .End();
    }

    private static MethodBuilder<TypeBuilder<FileBuilder>> Signature(TypeBuilder<FileBuilder> type, string name) =>
        type.Method(Cs.Generic("IEnumerable", Cs.Int), name).Public().Static()
            .Parameter(Cs.Int, First)
            .Parameter(Cs.Int, Count);

    private static CsStatement Rejected()
    {
        var start = NodeFactory.Cast(Cs.Type("long"), Cs.Id(First));
        var last = Cs.Binary(CsOperator.Subtract, Cs.Binary(CsOperator.Add, start, Cs.Id(Count)), Cs.Literal(1));
        var outside = Cs.Binary(
            CsOperator.OrElse,
            Cs.Binary(CsOperator.LessThan, Cs.Id(Count), Cs.Literal(0)),
            Cs.Binary(CsOperator.GreaterThan, last, Cs.Literal(int.MaxValue)));
        var thrown = NodeFactory.New(Cs.Type("ArgumentOutOfRangeException"), Cs.Literal(Count));
        return Cs.If(outside, Cs.Body(Cs.Throw(thrown)));
    }
}
