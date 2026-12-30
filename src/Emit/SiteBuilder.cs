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
                type = SlotStripes.AddTo(
                    type,
                    shape.RootLevel.Carrier,
                    site.ToString(),
                    name => Shared(shape, site, name));
            }

            type = QueryGate.AddTo(type, sites[site], site);
            if (shape.OverGenerated)
            {
                var taken = shape.IsGeneric ? RootSlot(shape, site) : Slot(shape, site, SlotStripes.Take);
                type = RootBuilder.AddSiteTo(type, shape, site, sites[site], taken);
            }

            foreach (var operand in OperandBuilder.Stages(shape))
            {
                type = OperandBuilder.AddSiteTo(type, shape, site, operand, sites[site]);
            }

            type = OpeningCall.AddTo(type, sites[site], site);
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

        return SlotStripes.AddTo(type, shape.RootLevel.Carrier, string.Empty, name => Shared(shape, site, name))
            .End().Build().Types[0];
    }

    private static CsExpression Shared(ChainShape shape, int site, string name)
    {
        CsType[] arguments = [.. shape.Parameters.Select(Cs.TypeParameter), Cs.Type(TagName + site)];
        if (!shape.IsGeneric)
        {
            return NodeFactory.GenericName(name, arguments);
        }

        var shared = Cs.Id(Emitter.InterceptorClassName).Member(name);
        return shared with { TypeArguments = new Values<CsType>(arguments) };
    }

    private static TypeBuilder<FileBuilder> AddStage(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int stage,
        ChainPlan plan,
        int site)
    {
        var shared = shape.Method(stage);
        var slot = Slot(shape, site, shape.Enters(stage) ? SlotStripes.Take : SlotStripes.Later);
        var argument = shape.ArgumentName(stage);
        CsExpression[] handed =
        [
            .. shape.ArgumentNames(stage).Select(name =>
                shape.IsSequence(stage) ? NodeFactory.NullForgiving(Cs.Id(name)) : Cs.Id(name)),
        ];
        CsExpression method = shape.HasAnUnreadKey(stage)
            ? NodeFactory.GenericName(shared, shape.StageParameters(stage).Select(Cs.TypeParameter))
            : Cs.Id(shared);
        CsExpression Shared(CsExpression input) => method.Call([input, .. handed, slot]);
        var location = plan.Stages[stage].Location;
        var gate = QueryGate.Before(plan, location, site, StandDown.Returned(shape, stage));
        var thin = ThinName(shared, site);
        var forwarded = Forwarder.Applies(shape, plan, stage);
        var written = forwarded ? Forwarder.Forwarded(thin) : thin;
        var declared = StageBuilder.Signature(type, shape, stage, written, asCalled: true);
        declared = (forwarded ? declared : declared.Attribute(LocationAttribute.Usage(location))).Attribute(Inlined());
        var body = StageBuilder.TakesInput(shape, stage)
            ? Deciding(shape, stage, argument, Shared, () => SlotCall(shape, site, SlotStripes.Take))
            : Handed(shape, stage, argument, Shared);
        type = declared.Body(
            [
                .. ImmutableSource.Opened(shape, stage), .. gate, .. StandDown.Link(shape, stage),
                .. FromEndLink.Statements(shape, stage), .. body,
            ])
            .End();
        return forwarded ? Forwarder.AddTo(type, shape, stage, thin, location) : type;
    }

    private static IEnumerable<CsStatement> Handed(
        ChainShape shape,
        int stage,
        string argument,
        Func<CsExpression, CsExpression> shared) =>
        shape.LeavesAtTheLink && (shape.Opened ? stage : shape.FirstWrapper) == 0
        ?
        [
            .. ForeignList.Link(shape, stage, argument),
            Cs.Return(shared(NodeFactory.NullForgiving(Cs.Id(shape.SourceName(stage))))),
        ]
        : [Cs.Return(shared(Source(shape, stage)))];

    private static CsExpression Source(ChainShape shape, int stage) => StandDown.TestsTheSource(shape, stage)
        ? NodeFactory.NullForgiving(Cs.Id(shape.SourceName(stage)))
        : Cs.Id(shape.SourceName(stage));

    private static IEnumerable<CsStatement> Deciding(
        ChainShape shape,
        int stage,
        string argument,
        Func<CsExpression, CsExpression> shared,
        Func<CsExpression> taken)
    {
        var (type, name) = StageBuilder.Input(shape, stage);
        if (shape.Enters(stage))
        {
            IEnumerable<CsStatement> left = shape.LeavesAtTheLink ? ForeignList.Link(shape, stage, argument) : [];
            return [.. left, .. StageBuilder.Entered(shape, argument), Cs.Return(shared(Cs.Id(name)))];
        }

        CsStatement[] started = EmptyStart.Applies(shape, stage)
            ? [EmptyStart.Statement(shape, stage, taken(), shared)]
            : [];
        IEnumerable<CsStatement> uncarried = HandedStart.Applies(shape, stage)
            ? HandedStart.Statements(shape, stage, argument, taken(), shared)
            : Uncarried(shape, stage, argument);
        return
        [
            CarrierGiven(shape.SourceName(stage), type, name, Cs.Return(shared(Cs.Id(name)))),
            .. OperandBuilder.Unwrapped(shape, stage, argument),
            .. started,
            .. uncarried,
        ];
    }

    // No carrier is the empty array of a collapsed link or a sequence System.Linq returned, which System.Linq answers.
    private static IEnumerable<CsStatement> Uncarried(ChainShape shape, int stage, string argument) =>
        shape.TakesReturned ? StandDown.Handed(shape, stage)
        : shape.LeavesAtTheLink && (stage >= shape.FirstWrapper || !EmptyArray.OverArray(shape))
            ? ForeignList.Later(shape, stage)
        : EmptyArray.PassedOn(shape, stage, argument);

    private static TypeBuilder<FileBuilder> AddTerminal(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        ChainPlan plan,
        int site)
    {
        var name = ThinName(shape.TerminalMethod, site);
        IEnumerable<CsStatement> guard =
        [
            .. QueryGate.Before(plan, plan.Terminal.Location, site, StandDown.Returned(shape)),
            .. Mode(shape, site),
        ];
        if (shape.OwnFrame)
        {
            var own = shape.AtSite(SlotCall(shape, site, SlotStripes.Put));
            return TerminalBuilder.AddSiteTo(type, own, name, plan.Terminal.Location, guard);
        }

        var method = TerminalBuilder.Signature(type, shape, name)
            .Attribute(LocationAttribute.Usage(plan.Terminal.Location))
            .Attribute(Inlined());
        if (!TerminalBuilder.TakesCarrier(shape))
        {
            return method.Body([.. guard, .. TerminalCall(shape, site, Cs.Id("source"))]).End();
        }

        var link = Cs.Id(TerminalBuilder.Link);
        return method.Body(
        [
            .. guard,
            CarrierGiven("source", shape.Carrier, TerminalBuilder.Link, TerminalCall(shape, site, link)),
            .. NoCarrier(shape),
        ]).End();
    }

    private static IEnumerable<CsStatement> NoCarrier(ChainShape shape) =>
        shape.TakesReturned ? EmptyArray.Uncarried(shape)
        : shape.LeavesAtTheLink ? ForeignList.Terminal(shape, Cs.Id("source"))
        : EmptyArray.Absent(shape);

    private static CsStatement[] Mode(ChainShape shape, int site) =>
    [
        .. StandDown.Terminal(shape, shape.Carrier, (compact, carrier) => TerminalCall(compact, site, carrier)),
    ];

    public static CsStatement CarrierGiven(string source, CsType carrier, string name, params CsStatement[] answer)
    {
        var test = NodeFactory.Is(Cs.Id(source), Cs.DeclarationPattern(carrier, name));
        return Cs.If(test, Cs.Body(answer));
    }

    private static CsStatement[] TerminalCall(ChainShape shape, int site, CsExpression input)
    {
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        CsExpression[] passed = [input, .. arguments, Slot(shape, site, SlotStripes.Put)];
        if (ThrownByTheCaller.Slotted(shape))
        {
            return ThrownByTheCaller.Called(shape, flag => Picked(shape, site, [.. passed, flag]));
        }

        var first = Cs.Return(Tagged(shape, 0).Call(passed));
        if (site == 0)
        {
            return [first];
        }

        return [Cs.If(NodeFactory.DynamicCode(), Cs.Body(Cs.Return(Tagged(shape, site).Call(passed)))), first];
    }

    private static CsExpression Picked(ChainShape shape, int site, CsExpression[] passed) => site == 0
        ? Tagged(shape, 0).Call(passed)
        : NodeFactory.Conditional(
            NodeFactory.DynamicCode(), Tagged(shape, site).Call(passed), Tagged(shape, 0).Call(passed));

    private static CsExpression Tagged(ChainShape shape, int site) => NodeFactory.GenericName(
        shape.TerminalMethod,
        [.. shape.TerminalParameters.Select(Cs.TypeParameter), Cs.Type(TagName + site)]);

    public static CsAttribute Inlined() => Impl("AggressiveInlining");

    public static CsAttribute Impl(params string[] options) => Cs.Attribute(
        Cs.Type(CompilerServices + "MethodImplAttribute"),
        Cs.AttributeArgument(options
            .Select(option => NodeFactory.TypeReference(Cs.Type(CompilerServices + "MethodImplOptions")).Member(option))
            .Aggregate((all, one) => Cs.Binary(CsOperator.BitwiseOr, all, one))));

    private static CsExpression Slot(ChainShape shape, int site, string accessor) =>
        NodeFactory.Ref(SlotCall(shape, site, accessor));

    private static CsExpression RootSlot(ChainShape shape, int site) => NodeFactory.Ref(
        NodeFactory.GenericName(HolderName + site, [RootBuilder.Element(shape)]).Member(SlotStripes.Take).Call());

    private static CsExpression SlotCall(ChainShape shape, int site, string accessor) => shape.IsGeneric
        ? NodeFactory.GenericName(HolderName + site, shape.Parameters.Select(Cs.TypeParameter))
            .Member(accessor).Call()
        : Cs.Id(accessor + site).Call();

    public static string ThinName(string shared, int site) => shared + "_" + site;
}
