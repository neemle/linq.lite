using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Whoever meets the root first takes a carrier and the links add to it; an empty array is handed on.
internal static class FrameLinks
{
    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, LinkNode node, FrameSource root)
    {
        var method = type.Method(FrameNames.Sequence(node.Output), node.Operator.ToString() + node.Link)
            .Public().Static()
            .Attribute(LocationAttribute.Usage(node.Location))
            .Attribute(SiteBuilder.Inlined())
            .Parameter(FrameNames.Sequence(node.Input), FrameNames.Source, "this");
        if (node.Taken is { } taken)
        {
            method = method.Parameter(TypeText.Parse(taken.DelegateType), taken.ParamName);
        }

        var enters = node.Link == 0 && !root.IsGenerated;
        return method.Body([.. enters ? Entered(node, root) : Appended(node, root)]).End();
    }

    private static IEnumerable<CsStatement> Entered(LinkNode node, FrameSource root)
    {
        var items = Cs.Id(CoreNames.Items);
        var held = root.Held[0].Type;
        return
        [
            ArgumentChecks.Rejected(FrameNames.Source),
            .. Checked(node),
            Cs.Local(held, CoreNames.Items, NodeFactory.Cast(held, Cs.Id(FrameNames.Source))),
            Cs.If(root.Declines(items), Cs.Body([.. Uncarried(node, root)])),
            Rented(),
            Set(FrameCarrier.SourceField, items),
            .. Stored(node),
            Cs.Return(Cs.Id(FrameNames.Chain)),
        ];
    }

    public static CsStatement Rented()
    {
        var taken = SlotStripes.Exchange(Cs.Id(SlotStripes.Take + FrameNames.Stripe).Call());
        var carrier = Cs.Binary(CsOperator.Coalesce, taken, NodeFactory.New(FrameNames.CarrierType));
        return Cs.Local(FrameNames.CarrierType, FrameNames.Chain, carrier);
    }

    public static CsStatement Set(string field, CsExpression value) =>
        Cs.Statement(Cs.Assign(FrameNames.Held(field), value));

    private static IEnumerable<CsStatement> Appended(LinkNode node, FrameSource root)
    {
        var carried = NodeFactory.Is(
            Cs.Id(FrameNames.Source),
            Cs.DeclarationPattern(FrameNames.CarrierType, FrameNames.Chain));
        return
        [
            .. Checked(node),
            Cs.If(carried, Cs.Body([.. Stored(node), Cs.Return(Cs.Id(FrameNames.Chain))])),
            .. Uncarried(node, root),
        ];
    }

    private static IEnumerable<CsStatement> Checked(LinkNode node) =>
        node.Taken is { } taken ? [ArgumentChecks.Rejected(taken.ParamName)] : [];

    private static IEnumerable<CsStatement> Stored(LinkNode node) =>
        node.Taken is { } taken ? [Set(FrameNames.Field(node), Cs.Id(taken.ParamName))] : [];

    private static IEnumerable<CsStatement> Uncarried(LinkNode node, FrameSource root)
    {
        CsExpression[] taken = node.Taken is { } argument ? [Cs.Id(argument.ParamName)] : [];
        return root.Uncarried(
            FrameSource.Linq(OperatorTraits.Method(node.Operator), [Cs.Id(FrameNames.Source), .. taken]),
            Cs.Return(EmptyArray.Of(TypeText.Parse(node.Output))));
    }
}
