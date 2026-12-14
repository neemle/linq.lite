using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class SiteBuilder
{
    private const string HolderName = "Site";

    public static IEnumerable<CsTypeDeclaration> Holders(ChainShape shape, int sites) =>
        shape.IsGeneric ? Enumerable.Range(0, sites).Select(site => Holder(shape, site)) : [];

    public static TypeBuilder<FileBuilder> AddTo(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        IReadOnlyList<ChainPlan> sites)
    {
        for (var site = 0; !shape.IsGeneric && site < sites.Count; site++)
        {
            type = type
                .Field(Cs.Nullable(shape.Carrier), ClosedSlotName(site))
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

    private static CsTypeDeclaration Holder(ChainShape shape, int site)
    {
        var type = Cs.Document(Emitter.Version).Class(HolderName + site).Modifier("file").Static();
        foreach (var parameter in shape.Parameters)
        {
            type = type.Generic(parameter);
        }

        return type
            .Field(Cs.Nullable(shape.Carrier), ChainShape.FreeSlotName)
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
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        var call = Cs.Id(shape.TerminalMethod).Call([Cs.Id("source"), .. arguments, Slot(shape, site)]);
        return TerminalBuilder.Signature(type, shape, ThinName(shape.TerminalMethod, site))
            .Attribute(LocationAttribute.Usage(plan.Terminal.Location))
            .Body(Cs.Return(call)).End();
    }

    private static CsExpression Slot(ChainShape shape, int site) => NodeFactory.Ref(shape.IsGeneric
        ? NodeFactory.GenericName(HolderName + site, shape.Parameters.Select(Cs.TypeParameter))
            .Member(ChainShape.FreeSlotName)
        : Cs.Id(ClosedSlotName(site)));

    private static string ClosedSlotName(int site) => ChainShape.FreeSlotName + site;

    private static string ThinName(string shared, int site) => shared + "_" + site;

    private static CsAttribute ThreadStatic() => Cs.Attribute(Cs.Type("ThreadStatic"));
}
