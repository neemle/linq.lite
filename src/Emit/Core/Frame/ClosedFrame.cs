using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.CSharpComposer.Rendering;

namespace LinqLite.Emit.Core;

// The document of one closed site and one segment. Generic sites, carried types and shared shapes are not here yet.
internal static class ClosedFrame
{
    public static CsDocument Document(CorePlan plan, string scope)
    {
        var imports = NodeFactory.Namespace(Emitter.GeneratedNamespace + "." + scope, Emitter.Imports);
        var source = CoreSources.Of(plan.First.Source.Kind).Type(plan.First.Source);
        CsNode[] members =
        [
            LocationAttribute.Alias(),
            .. KernelWriter.Helpers(plan),
            FrameCarrier.Declaration(plan, source),
            .. FarStripes.Declarations(),
            Interceptors(plan, source),
        ];
        var scoped = imports with { Items = new Values<CsNode>([.. imports.Items, .. members]) };
        var attribute = NodeFactory.Namespace(LocationAttribute.Namespace, LocationAttribute.Declaration());
        return NodeFactory.Document(Emitter.Version, Emitter.Annotated, attribute, scoped) with
        {
            NullableContext = NullableMode.Omit,
        };
    }

    private static CsTypeDeclaration Interceptors(CorePlan plan, CsType source)
    {
        var type = Cs.Document(Emitter.Version).Class(Emitter.InterceptorClassName).Modifier("file").Static();
        type = SlotStripes.AddTo(type, FrameNames.CarrierType, FrameNames.Stripe);
        type = plan.Stages.Aggregate(type, (members, node) => FrameLinks.AddTo(members, node, source));
        return FrameTerminal.AddTo(type, plan, source).End().Build().Types[0];
    }
}
