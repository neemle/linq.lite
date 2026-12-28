using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The call of Range or Repeat: System.Linq's own under its size switch, else its check and empty array or a carrier.
internal static class FrameRoot
{
    private const string Count = "count";

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, CorePlan plan, FrameSource root)
    {
        if (!root.IsGenerated)
        {
            return type;
        }

        var source = plan.First.Source;
        var kind = source.Kind == SourceKind.Range ? RootKind.Range : RootKind.Repeat;
        var first = kind == RootKind.Range ? "start" : "element";
        var element = TypeText.Parse(source.Element);
        return type.Method(Cs.Generic("IEnumerable", element), kind.ToString())
            .Public().Static()
            .Attribute(LocationAttribute.Usage(source.Location!))
            .Attribute(SiteBuilder.Inlined())
            .Parameter(root.Held[0].Type, first)
            .Parameter(Cs.Int, Count)
            .Body([.. Entered(kind, first, element)])
            .End();
    }

    private static IEnumerable<CsStatement> Entered(RootKind kind, string first, CsType element)
    {
        var none = Cs.Binary(CsOperator.Equal, Cs.Id(Count), Cs.Literal(0));
        var linq = FrameSource.Linq(kind.ToString(), Cs.Id(first), Cs.Id(Count));
        return
        [
            Cs.If(StandDown.On, Cs.Body(linq)),
            RootBuilder.Rejected(kind, Cs.Id(first)),
            Cs.If(none, Cs.Body(Cs.Return(EmptyArray.Of(element)))),
            FrameLinks.Rented(),
            FrameLinks.Set(FrameCarrier.SourceField, Cs.Id(first)),
            FrameLinks.Set(FrameCarrier.SizeField, Cs.Id(Count)),
            Cs.Return(Cs.Id(FrameNames.Chain)),
        ];
    }
}
