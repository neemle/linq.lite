using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The interceptor of the Cast or OfType before a chain: no iterator, the array goes on to links that know its type.
internal static class OpeningCall
{
    private const string Source = "source";

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainPlan plan, int site)
    {
        if (plan.Opening is not { } opening)
        {
            return type;
        }

        var element = TypeText.Parse(plan.ElementType);
        var sequence = Cs.Generic("IEnumerable", element);
        var handed = NodeFactory.Generic("global::System.Runtime.CompilerServices.Unsafe", "As", sequence);
        return type.Method(sequence, SiteBuilder.ThinName(opening.Method, site)).Public().Static()
            .Parameter(Cs.Type("global::System.Collections.IEnumerable"), Source, "this")
            .Attribute(LocationAttribute.Usage(opening.Location))
            .Attribute(SiteBuilder.Inlined())
            .Body(
            [
                .. QueryGate.Before(plan, opening.Location, site, Cs.Return(
                    StandDown.Opened(opening.Method, plan.ElementType, Cs.Id(Source)))),
                StandDown.Opening(opening.Method, plan.ElementType),
                ArgumentChecks.Rejected(Source),
                Cs.Return(handed.Call(Cs.Id(Source))),
            ])
            .End();
    }
}
