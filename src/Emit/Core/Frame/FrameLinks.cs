using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The first link takes a carrier and the later ones add to it; an empty array is handed on as System.Linq does.
internal static class FrameLinks
{
    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, StageNode node, CsType source)
    {
        var method = type.Method(FrameNames.Sequence(node.Output), node.Operator.ToString() + node.Link)
            .Public().Static()
            .Attribute(LocationAttribute.Usage(node.Location))
            .Attribute(SiteBuilder.Inlined())
            .Parameter(FrameNames.Sequence(node.Input), FrameNames.Source, "this")
            .Parameter(TypeText.Parse(node.Lambda.DelegateType), node.Lambda.ParamName);
        return method.Body([.. node.Link == 0 ? Entered(node, source) : Appended(node)]).End();
    }

    private static IEnumerable<CsStatement> Entered(StageNode node, CsType source)
    {
        var items = Cs.Id(CoreNames.Items);
        var chain = Cs.Id(FrameNames.Chain);
        var taken = SlotStripes.Exchange(Cs.Id(SlotStripes.Take + FrameNames.Stripe).Call());
        var carrier = Cs.Binary(CsOperator.Coalesce, taken, NodeFactory.New(FrameNames.CarrierType));
        var none = Cs.Binary(CsOperator.Equal, items.Member("Length"), Cs.Literal(0));
        return
        [
            ArgumentChecks.Rejected(FrameNames.Source),
            ArgumentChecks.Rejected(node.Lambda.ParamName),
            Cs.Local(source, CoreNames.Items, NodeFactory.Cast(source, Cs.Id(FrameNames.Source))),
            Cs.If(none, Cs.Body(Handed(node))),
            Cs.Local(FrameNames.CarrierType, FrameNames.Chain, carrier),
            Set(FrameCarrier.SourceField, items),
            Set(FrameNames.Field(node), Cs.Id(node.Lambda.ParamName)),
            Cs.Return(chain),
        ];
    }

    private static IEnumerable<CsStatement> Appended(StageNode node)
    {
        var carried = NodeFactory.Is(
            Cs.Id(FrameNames.Source),
            Cs.DeclarationPattern(FrameNames.CarrierType, FrameNames.Chain));
        return
        [
            ArgumentChecks.Rejected(node.Lambda.ParamName),
            Cs.If(carried, Cs.Body(
                Set(FrameNames.Field(node), Cs.Id(node.Lambda.ParamName)),
                Cs.Return(Cs.Id(FrameNames.Chain)))),
            Handed(node),
        ];
    }

    private static CsStatement Handed(StageNode node) =>
        Cs.Return(EmptyArray.Of(TypeText.Parse(node.Output)));

    private static CsStatement Set(string field, CsExpression value) =>
        Cs.Statement(Cs.Assign(FrameNames.Held(field), value));
}
