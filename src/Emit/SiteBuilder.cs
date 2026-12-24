using System;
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
        if (sites.Count > 0)
        {
            type = SlotStripes.Declare(type, shape.RootLevel.Carrier, shape.Parameters);
        }

        for (var site = 0; site < sites.Count; site++)
        {
            if (!shape.IsGeneric)
            {
                type = SlotStripes.AddTo(type, shape.RootLevel.Carrier, site.ToString(), Wide(shape, site));
            }

            for (var stage = 0; stage < sites[site].Stages.Length; stage++)
            {
                type = AddStage(type, shape, stage, sites[site], site);
            }

            type = AddTerminal(type, shape, sites[site], site);
        }

        return shape.PerSite ? AddWrappers(type, shape) : type;
    }

    // A shape of one site has its bodies in the interceptor class itself; a wrapper takes each call of the site.
    private static TypeBuilder<FileBuilder> AddWrappers(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        for (var stage = 0; stage < shape.Plan.Stages.Length; stage++)
        {
            var name = shape.Method(stage);
            var method = StageBuilder.Signature(type, shape, stage, ThinName(name, 0))
                .Attribute(LocationAttribute.Usage(shape.Plan.Stages[stage].Location))
                .Attribute(Inlined());
            CsExpression[] passed = [Cs.Id(shape.SourceName(stage)), Cs.Id(shape.ArgumentName(stage))];
            var body = Body(name, shape.StageParameters(stage), passed);
            type = method.Body(StandDown.Link(shape, stage), body).End();
        }

        var terminal = shape.Plan.Terminal;
        var arguments = terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        var call = Body(shape.TerminalMethod, shape.TerminalParameters, [Cs.Id("source"), .. arguments]);
        return TerminalBuilder.Signature(type, shape, ThinName(shape.TerminalMethod, 0))
            .Attribute(LocationAttribute.Usage(terminal.Location))
            .Attribute(Inlined())
            .Body(StandDown.Terminal(shape), call)
            .End();
    }

    private static CsStatement Body(string method, IEnumerable<string> types, CsExpression[] arguments)
    {
        var target = NodeFactory.GenericName(method, types.Select(TypeText.Parse));
        return Cs.Return(target.Call(arguments));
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

        return SlotStripes.AddTo(type, shape.RootLevel.Carrier, string.Empty, Wide(shape, site))
            .End().Build().Types[0];
    }

    private static CsExpression Wide(ChainShape shape, int site)
    {
        CsType[] arguments = [.. shape.Parameters.Select(Cs.TypeParameter), Cs.Type(TagName + site)];
        if (!shape.IsGeneric)
        {
            return NodeFactory.GenericName(SlotStripes.Wide, arguments);
        }

        var wide = Cs.Id(Emitter.InterceptorClassName).Member(SlotStripes.Wide);
        return wide with { TypeArguments = new Values<CsType>(arguments) };
    }

    private static TypeBuilder<FileBuilder> AddStage(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int stage,
        ChainPlan plan,
        int site)
    {
        var shared = shape.Method(stage);
        var slot = Slot(shape, site, stage == 0 ? SlotStripes.Take : SlotStripes.Put);
        var argument = shape.ArgumentName(stage);
        var handed = shape.IsSequence(stage) ? NodeFactory.NullForgiving(Cs.Id(argument)) : Cs.Id(argument);
        CsExpression Shared(CsExpression input) => Cs.Id(shared).Call(input, handed, slot);
        var method = StageBuilder.Signature(type, shape, stage, ThinName(shared, site))
            .Attribute(LocationAttribute.Usage(plan.Stages[stage].Location))
            .Attribute(Inlined());
        var body = EmptyArray.InInterceptor(shape)
            ? Deciding(shape, stage, argument, Shared)
            : Handed(shape, stage, argument, Shared);
        return method.Body([StandDown.Link(shape, stage), .. body]).End();
    }

    private static IEnumerable<CsStatement> Handed(
        ChainShape shape,
        int stage,
        string argument,
        Func<CsExpression, CsExpression> shared) => shape.LeavesForeignLists
        ?
        [
            ForeignList.Link(shape, stage, argument),
            Cs.Return(shared(NodeFactory.NullForgiving(Cs.Id(shape.SourceName(stage))))),
        ]
        : [Cs.Return(shared(Cs.Id(shape.SourceName(stage))))];

    private static IEnumerable<CsStatement> Deciding(
        ChainShape shape,
        int stage,
        string argument,
        Func<CsExpression, CsExpression> shared)
    {
        var (type, name) = StageBuilder.Input(shape, stage);
        if (stage == 0)
        {
            return [.. StageBuilder.Checked(shape, argument), Cs.Return(shared(Cs.Id(name)))];
        }

        return
        [
            CarrierGiven(type, name, shared(Cs.Id(name))),
            .. EmptyArray.PassedOn(shape, stage, argument),
        ];
    }

    private static TypeBuilder<FileBuilder> AddTerminal(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        ChainPlan plan,
        int site)
    {
        var name = ThinName(shape.TerminalMethod, site);
        if (shape.OwnFrame)
        {
            var own = shape.AtSite(SlotCall(shape, site, SlotStripes.Put));
            return TerminalBuilder.AddSiteTo(type, own, name, plan.Terminal.Location);
        }

        var method = TerminalBuilder.Signature(type, shape, name)
            .Attribute(LocationAttribute.Usage(plan.Terminal.Location))
            .Attribute(Inlined());
        var guard = StandDown.Terminal(shape);
        if (!TerminalBuilder.TakesCarrier(shape))
        {
            return method.Body(guard, Cs.Return(TerminalCall(shape, site, Cs.Id("source")))).End();
        }

        var link = Cs.Id(TerminalBuilder.Link);
        return method.Body(
        [
            guard,
            CarrierGiven(shape.Carrier, TerminalBuilder.Link, TerminalCall(shape, site, link)),
            .. NoCarrier(shape),
        ]).End();
    }

    private static IEnumerable<CsStatement> NoCarrier(ChainShape shape) => shape.LeavesForeignLists
        ? [Cs.Return(ForeignList.Terminal(shape, Cs.Id("source")))]
        : EmptyArray.Absent(shape);

    private static CsStatement CarrierGiven(CsType carrier, string name, CsExpression call)
    {
        var test = NodeFactory.Is(Cs.Id("source"), Cs.DeclarationPattern(carrier, name));
        return Cs.If(test, Cs.Body(Cs.Return(call)));
    }

    private static CsExpression TerminalCall(ChainShape shape, int site, CsExpression input)
    {
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        CsExpression[] passed = [input, .. arguments, Slot(shape, site, SlotStripes.Put)];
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

    public static CsAttribute Inlined() => Impl("AggressiveInlining");

    public static CsAttribute Impl(string option) => Cs.Attribute(
        Cs.Type(CompilerServices + "MethodImplAttribute"),
        Cs.Arg(NodeFactory.TypeReference(Cs.Type(CompilerServices + "MethodImplOptions")).Member(option)));

    private static CsExpression Slot(ChainShape shape, int site, string accessor) =>
        NodeFactory.Ref(SlotCall(shape, site, accessor));

    private static CsExpression SlotCall(ChainShape shape, int site, string accessor) => shape.IsGeneric
        ? NodeFactory.GenericName(HolderName + site, shape.Parameters.Select(Cs.TypeParameter))
            .Member(accessor).Call()
        : Cs.Id(accessor + site).Call();

    private static string ThinName(string shared, int site) => shared + "_" + site;
}
