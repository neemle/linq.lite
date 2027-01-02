using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Whoever meets the root first takes a carrier and the links add to it; what the frame declines goes to System.Linq.
internal static class FrameLinks
{
    public static TypeBuilder<FileBuilder> AddTo(
        TypeBuilder<FileBuilder> type,
        CorePlan plan,
        int at,
        FrameSource root)
    {
        var node = plan.Links[at];
        var taken = at == 0 ? FrameNames.Sequence(node.Input) : FrameNames.Returned(plan.Links[at - 1]);
        var method = type.Method(FrameNames.Returned(node), node.Operator.ToString() + node.Link)
            .Public().Static()
            .Attribute(LocationAttribute.Usage(node.Location))
            .Attribute(SiteBuilder.Inlined())
            .Parameter(taken, FrameNames.Source, "this");
        foreach (var argument in node.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.Type), argument.ParamName);
        }

        var enters = at == 0 && !root.IsGenerated;
        var empty = plan.Links.Take(at + 1).All(link => link.OnEmptyArray == EmptyAnswer.AnswersEmpty);
        return method.Body([.. enters ? Entered(node, root) : Appended(node, root, empty)]).End();
    }

    public static CsStatement Rented()
    {
        var slot = Cs.Id(SlotStripes.Take + FrameNames.Stripe).Call();
        var taken = SlotStripes.Exchange(FrameNames.CarrierType, slot);
        var carrier = Cs.Binary(CsOperator.Coalesce, taken, NodeFactory.New(FrameNames.CarrierType));
        return Cs.Local(FrameNames.CarrierType, FrameNames.Chain, carrier);
    }

    public static CsStatement Set(string field, CsExpression value) =>
        Cs.Statement(Cs.Assign(FrameNames.Held(field), value));

    private static IEnumerable<CsStatement> Entered(LinkNode node, FrameSource root)
    {
        var items = Cs.Id(CoreNames.Items);
        var held = root.Held[0].Type;
        var empty = node.OnEmptyArray == EmptyAnswer.AnswersEmpty;
        return
        [
            ArgumentChecks.Rejected(FrameNames.Source),
            .. Checked(node),
            Cs.Local(held, CoreNames.Items, NodeFactory.Cast(held, Cs.Id(FrameNames.Source))),
            Cs.If(root.Declines(items, node.OnEmptyArray), Cs.Body([.. Uncarried(node, root, empty)])),
            Rented(),
            Set(FrameCarrier.SourceField, items),
            .. Stored(node),
            Cs.Return(Cs.Id(FrameNames.Chain)),
        ];
    }

    private static IEnumerable<CsStatement> Appended(LinkNode node, FrameSource root, bool empty)
    {
        var carried = NodeFactory.Is(
            Cs.Id(FrameNames.Source),
            Cs.DeclarationPattern(FrameNames.CarrierType, FrameNames.Chain));
        return
        [
            .. Checked(node),
            Cs.If(carried, Cs.Body([.. Stored(node), Cs.Return(Cs.Id(FrameNames.Chain))])),
            .. Uncarried(node, root, empty),
        ];
    }

    private static IEnumerable<CsStatement> Checked(LinkNode node) => node.Arguments
        .Where(argument => argument.Check != LinkCheck.None)
        .Select(argument => argument.Check == LinkCheck.NotNull
            ? ArgumentChecks.Rejected(argument.ParamName)
            : ArgumentChecks.BelowOne(argument.ParamName));

    private static IEnumerable<CsStatement> Stored(LinkNode node) => FrameNames.Values(node)
        .Zip(node.Arguments, (value, argument) => Set(value.Field, Cs.Id(argument.ParamName)));

    private static IEnumerable<CsStatement> Uncarried(LinkNode node, FrameSource root, bool empty)
    {
        var passed = node.Arguments.Select(argument => (CsExpression)Cs.Id(argument.ParamName));
        CsExpression[] arguments = [Cs.Id(FrameNames.Source), .. passed];
        return root.Uncarried(
            empty,
            FrameSource.Linq(OperatorTraits.Method(node.Operator), arguments),
            Cs.Return(EmptyArray.Of(TypeText.Parse(node.Output))));
    }
}
