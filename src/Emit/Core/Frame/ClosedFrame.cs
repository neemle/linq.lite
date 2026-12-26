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
        var root = FrameSource.Of(plan);
        CsNode[] members =
        [
            LocationAttribute.Alias(),
            .. KernelWriter.Helpers(root.Loop),
            .. FrameSource.Declarations(),
            FrameCarrier.Declaration(plan, root),
            .. FarStripes.Declarations(),
            Interceptors(plan, root),
        ];
        var scoped = imports with { Items = new Values<CsNode>([.. imports.Items, .. members]) };
        var attribute = NodeFactory.Namespace(LocationAttribute.Namespace, LocationAttribute.Declaration());
        return NodeFactory.Document(Emitter.Version, Emitter.Annotated, attribute, scoped) with
        {
            NullableContext = NullableMode.Omit,
        };
    }

    private static CsTypeDeclaration Interceptors(CorePlan plan, FrameSource root)
    {
        var type = Cs.Document(Emitter.Version).Class(Emitter.InterceptorClassName).Modifier("file").Static();
        type = SlotStripes.AddTo(type, FrameNames.CarrierType, FrameNames.Stripe);
        type = FrameRoot.AddTo(type, plan, root);
        type = Enumerable.Range(0, plan.Links.Length)
            .Aggregate(type, (members, at) => FrameLinks.AddTo(members, plan, at, root));
        return FrameTerminal.AddTo(type, plan, root).End().Build().Types[0];
    }
}
