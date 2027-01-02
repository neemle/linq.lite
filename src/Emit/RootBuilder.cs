using System.Collections.Generic;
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
        ChainPlan plan,
        CsExpression slot) =>
        Signature(type, shape, Name(shape) + "_" + site)
            .Attribute(LocationAttribute.Usage(plan.RootLocation!))
            .Attribute(SiteBuilder.Inlined())
            .Body(
            [
                .. QueryGate.Before(plan, plan.RootLocation!, site, Linq(shape.Plan.Root, Cs.Id(First(shape)))),
                .. Checked(shape),
                Cs.Return(Cs.Id(Name(shape)).Call(Cs.Id(First(shape)), Cs.Id(Count), slot)),
            ])
            .End();

    public static CsStatement Linq(RootKind kind, CsExpression first) =>
        Cs.Return(ForeignList.Linq(kind.ToString()).Call(first, Cs.Id(Count)));

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (!shape.OverGenerated)
        {
            return type;
        }

        var method = Signature(type, shape, Name(shape));
        if (!shape.PerSite)
        {
            method = shape.BareOverGenericRoot ? method.Attribute(SiteBuilder.Inlined()) : method;
            return method.Parameter(Cs.Nullable(Carrier(shape)), ChainShape.SlotName, "ref")
                .Body([.. Rented(shape, Cs.Id(ChainShape.SlotName))])
                .End();
        }

        var slot = NodeFactory.GenericName(Holder(shape).ClassName, [Element(shape)]).Member(SlotStripes.Take).Call();
        return method
            .Attribute(LocationAttribute.Usage(shape.Plan.RootLocation!))
            .Attribute(SiteBuilder.Inlined())
            .Body([.. Checked(shape), .. Rented(shape, slot)])
            .End();
    }

    public static CsType Element(ChainShape shape) => shape.Plan.Root == RootKind.Range
        ? Cs.Int
        : TypeText.Parse(shape.SignatureText(0));

    private static ChainShape Holder(ChainShape shape) => (shape.Prefix ?? shape).RootLevel;

    private static CsType Carrier(ChainShape shape) => shape.IsGeneric
        ? Cs.Generic(Holder(shape).ClassName, Element(shape))
        : Holder(shape).Carrier;

    private static IEnumerable<CsStatement> Rented(ChainShape shape, CsExpression slot)
    {
        var chain = Cs.Id(TerminalBuilder.Chain);
        var carrier = Carrier(shape);
        var items = shape.IsGeneric && shape.Plan.Root == RootKind.Range ? RangeItems.Type(Cs.Int) : shape.Root;
        var first = Cs.Id(First(shape));
        var held = NodeFactory.New(items, first, Bound(shape.Plan.Root, first));
        var rented = Cs.Binary(CsOperator.Coalesce, SlotStripes.Exchange(carrier, slot), NodeFactory.New(carrier));
        return
        [
            Cs.Local(carrier, TerminalBuilder.Chain, rented),
            Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), held)),
            Cs.Return(chain),
        ];
    }

    private static CsStatement[] Checked(ChainShape shape) =>
    [
        .. shape.SizeOptimised.Mirrored
            ? []
            : new[] { StandDown.Root(shape, [Cs.Id(First(shape)), Cs.Id(Count)]) },
        Rejected(shape.Plan.Root, Cs.Id(First(shape))),
        Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(Count), Cs.Literal(0)),
            Cs.Body(Cs.Return(EmptyArray.Of(Element(shape))))),
    ];

    private static string First(ChainShape shape) => shape.Plan.Root == RootKind.Range ? "start" : "element";

    public static CsExpression Bound(RootKind kind, CsExpression first) => kind == RootKind.Range
        ? Arithmetic.Sum(first, Cs.Id(Count))
        : Cs.Id(Count);

    private static MethodBuilder<TypeBuilder<FileBuilder>> Signature(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name)
    {
        var element = Element(shape);
        var method = type.Method(Cs.Generic("IEnumerable", element), name).Public().Static()
            .Parameter(element, First(shape))
            .Parameter(Cs.Int, Count);
        return shape.IsGeneric && shape.Plan.Root == RootKind.Repeat ? method.Generic(shape.SignatureText(0)) : method;
    }

    public static CsStatement Rejected(RootKind kind, CsExpression first)
    {
        var negative = Cs.Binary(CsOperator.LessThan, Cs.Id(Count), Cs.Literal(0));
        var outside = kind == RootKind.Range
            ? Cs.Binary(CsOperator.OrElse, negative, PastTheLast(first))
            : negative;
        var thrown = NodeFactory.New(Cs.Type("ArgumentOutOfRangeException"), Cs.Literal(Count));
        return Cs.If(outside, Cs.Body(Cs.Throw(thrown)));
    }

    private static CsExpression PastTheLast(CsExpression start)
    {
        var end = Arithmetic.Sum(NodeFactory.Cast(Cs.Type("long"), start), Cs.Id(Count));
        var last = Arithmetic.Difference(end, Cs.Literal(1));
        return Cs.Binary(CsOperator.GreaterThan, last, Cs.Literal(int.MaxValue));
    }
}
