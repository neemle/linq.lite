using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class SiteBuilder
{
    private const string HolderName = "Site";

    private const string TagName = "Tag";

    private const string CompilerServices = "global::System.Runtime.CompilerServices.";

    public static IEnumerable<CsTypeDeclaration> Holders(ChainShape shape, int sites) =>
        shape.IsGeneric ? Enumerable.Range(0, sites).Select(site => Holder(shape, site)) : [];

    public static IEnumerable<CsTypeDeclaration> Tags(int sites) => Enumerable.Range(0, sites).Select(Tag);

    public static TypeBuilder<FileBuilder> AddTo(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        IReadOnlyList<ChainPlan> sites)
    {
        for (var site = 0; !shape.IsGeneric && site < sites.Count; site++)
        {
            type = type
                .Field(Cs.Nullable(shape.RootLevel.Carrier), ClosedSlotName(site))
                .Attribute(ThreadStatic()).Private().Static().End();
        }

        for (var site = 0; site < sites.Count; site++)
        {
            for (var stage = 0; stage < sites[site].Stages.Length; stage++)
            {
                type = AddStage(type, shape, stage, sites[site], site);
            }

            type = AddTerminal(type, shape, sites[site], site);
        }

        return type;
    }

    private static CsTypeDeclaration Tag(int site) =>
        Cs.Document(Emitter.Version).Struct(TagName + site).Modifier("file").End().Build().Types[0];

    private static CsTypeDeclaration Holder(ChainShape shape, int site)
    {
        var type = Cs.Document(Emitter.Version).Class(HolderName + site).Modifier("file").Static();
        foreach (var parameter in shape.Parameters)
        {
            type = type.Generic(parameter);
        }

        return type
            .Field(Cs.Nullable(shape.RootLevel.Carrier), ChainShape.FreeSlotName)
            .Attribute(ThreadStatic()).Internal().Static().End()
            .End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> AddStage(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int stage,
        ChainPlan plan,
        int site)
    {
        var shared = shape.Method(stage);
        var call = Cs.Id(shared).Call(Cs.Id("source"), Cs.Id(shape.ArgumentName(stage)), Slot(shape, site));
        return StageBuilder.Signature(type, shape, stage, ThinName(shared, site))
            .Attribute(LocationAttribute.Usage(plan.Stages[stage].Location))
            .Body(Cs.Return(call)).End();
    }

    private static TypeBuilder<FileBuilder> AddTerminal(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        ChainPlan plan,
        int site)
    {
        return TerminalBuilder.Signature(type, shape, ThinName(shape.TerminalMethod, site))
            .Attribute(LocationAttribute.Usage(plan.Terminal.Location))
            .Attribute(Inlined())
            .Body(Cs.Return(TerminalCall(shape, site))).End();
    }

    private static CsExpression TerminalCall(ChainShape shape, int site)
    {
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        CsExpression[] passed = [Cs.Id("source"), .. arguments, Slot(shape, site)];
        var first = Tagged(shape, 0).Call(passed);
        if (site == 0)
        {
            return first;
        }

        var jit = NodeFactory.TypeReference(Cs.Type(CompilerServices + "RuntimeFeature"))
            .Member("IsDynamicCodeSupported");
        return NodeFactory.Conditional(jit, Tagged(shape, site).Call(passed), first);
    }

    private static CsExpression Tagged(ChainShape shape, int site) => NodeFactory.GenericName(
        shape.TerminalMethod,
        [.. shape.TerminalParameters.Select(Cs.TypeParameter), Cs.Type(TagName + site)]);

    public static CsAttribute Inlined() => Cs.Attribute(
        Cs.Type(CompilerServices + "MethodImpl"),
        Cs.Arg(NodeFactory.TypeReference(Cs.Type(CompilerServices + "MethodImplOptions"))
            .Member("AggressiveInlining")));

    private static CsExpression Slot(ChainShape shape, int site) => NodeFactory.Ref(shape.IsGeneric
        ? NodeFactory.GenericName(HolderName + site, shape.Parameters.Select(Cs.TypeParameter))
            .Member(ChainShape.FreeSlotName)
        : Cs.Id(ClosedSlotName(site)));

    private static string ClosedSlotName(int site) => ChainShape.FreeSlotName + site;

    private static string ThinName(string shared, int site) => shared + "_" + site;

    private static CsAttribute ThreadStatic() => Cs.Attribute(Cs.Type("ThreadStatic"));
}
