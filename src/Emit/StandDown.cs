using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Size-optimised: compact or System.Linq's own call; only JIT refuses a null first, one frame less (LINQ-597, 363).
internal static class StandDown
{
    internal const string TypeName = "Mode";

    private const string PropertyName = "IsSizeOptimized";

    private const string Switch = "System.Linq.Enumerable.IsSizeOptimized";

    private const string Value = "on";

    private const string ValueTest = "IsValue";

    private const string Given = "compact";

    public static CsExpression On => Cs.Id(TypeName).Member(PropertyName);

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (!shape.SizeOptimised.ReadsTheSwitch)
        {
            return [];
        }

        var type = Switched(Cs.Document(Emitter.Version).Class(TypeName).Modifier("file").Static());
        return [(shape.SizeOptimised.AsksForTypes ? Tested(type) : type).End().Build().Types[0]];
    }

    public static CsExpression IsValue(CsType type) =>
        (Cs.Id(TypeName).Member(ValueTest) with { TypeArguments = new Values<CsType>([type]) }).Call();

    private static TypeBuilder<FileBuilder> Tested(TypeBuilder<FileBuilder> type) =>
        type.Method(Cs.Type("bool"), ValueTest).Internal().Static().Generic("T").Attribute(SiteBuilder.Inlined())
            .Body(Cs.Return(NodeFactory.TypeOf(Cs.TypeParameter("T")).Member("IsValueType"))).End();

    private static TypeBuilder<FileBuilder> Switched(TypeBuilder<FileBuilder> type) =>
        type.Property(Cs.Type("bool"), PropertyName)
            .Attribute(Cs.Attribute(
                Cs.Type("global::System.Diagnostics.CodeAnalysis.FeatureSwitchDefinitionAttribute"),
                Cs.AttributeArgument(Cs.Literal(Switch))))
            .Internal().Static().Get().Initialize(Read()).End();

    public static IEnumerable<CsStatement> Link(ChainShape shape, int stage)
    {
        if (!shape.SizeOptimised.Mirrored)
        {
            return [Cs.If(On, Cs.Body(Delegated(Refused(shape, stage), Returned(shape, stage))))];
        }

        return shape.SizeOptimised.Guarded
            ? [When(ForeignList.Uncarried(shape, stage), Returned(shape, stage))]
            : [];
    }

    public static CsStatement Opening(string method, string element) =>
        Cs.If(On, Cs.Body(Cs.Return(Call(method, [element], [Cs.Id("source")]))));

    public static CsExpression Opened(string method, string element, CsExpression source) =>
        Call(method, [element], [source]);

    public static CsStatement Terminal(ChainShape shape) => Cs.If(On, Cs.Body(Delegated(shape)));

    public static CsStatement[] Delegated(ChainShape shape, params CsStatement[] first) =>
        Delegated([.. first, .. Refused(shape)], Returned(shape));

    private static CsStatement[] Delegated(IEnumerable<CsStatement> refused, CsStatement returned)
    {
        CsStatement[] tests = [.. refused];
        return tests.Length == 0 ? [returned] : [Cs.If(NodeFactory.DynamicCode(), Cs.Body(tests)), returned];
    }

    public static CsStatement[] Handed(ChainShape shape) => [.. Refused(shape), Returned(shape)];

    public static CsStatement[] Handed(ChainShape shape, int stage) =>
        [.. Refused(shape, stage), Returned(shape, stage)];

    private static IEnumerable<CsStatement> Refused(ChainShape shape) =>
        shape.CheckedArguments.Select(argument => ArgumentChecks.Rejected(argument.Name));

    private static IEnumerable<CsStatement> Refused(ChainShape shape, int stage)
    {
        if (shape.Enters(stage))
        {
            yield return ArgumentChecks.Rejected(shape.SourceName(stage));
        }

        if (shape.IsChecked(stage))
        {
            yield return ArgumentChecks.Rejected(shape.ArgumentName(stage));
        }

        foreach (var name in shape.CheckedRest(stage))
        {
            yield return ArgumentChecks.Rejected(name);
        }
    }

    public static bool TestsTheSource(ChainShape shape, int stage) =>
        stage == 0 && shape.SizeOptimised is { Mirrored: true, Guarded: true };

    public static CsStatement Returned(ChainShape shape, int stage) => Cs.Return(
        shape.Plan.Stages[stage].Origin is { } origin
            ? Call(
                OperatorTraits.Method(origin),
                shape.Plan.Stages[stage].TypeArguments,
                [Cs.Id(shape.SourceName(stage)), Cs.Id(FromEndLink.Count)])
            : OperatorTraits.Later(shape.Plan.Stages[stage].Operator)
            ? Named(shape, stage)
            : Called(shape, stage, Cs.Id(shape.SourceName(stage)), Cs.Id(shape.ArgumentName(stage))));

    private static CsExpression Named(ChainShape shape, int stage)
    {
        var link = shape.Plan.Stages[stage];
        CsExpression[] arguments =
        [
            Cs.Id(shape.SourceName(stage)),
            .. shape.ArgumentNames(stage).Select(Cs.Id),
        ];
        return Call(OperatorTraits.Method(link.Operator), link.TypeArguments, arguments);
    }

    public static CsExpression Called(
        ChainShape shape,
        int stage,
        CsExpression source,
        CsExpression argument,
        params CsExpression[] rest)
    {
        var link = shape.Plan.Stages[stage];
        var op = link.Operator;
        if (OperatorTraits.Later(op))
        {
            CsExpression[] taken = shape.HasArgument(stage) ? [source, argument, .. rest] : [source];
            return Call(OperatorTraits.Method(op), link.TypeArguments, taken);
        }

        var input = shape.ConsumedText(stage);
        string[] types = OperatorTraits.Maps(op) ? [input, shape.SignatureText(stage + 1)] : [input];
        return Call(OperatorTraits.Method(op), types, [source, argument]);
    }

    public static CsStatement Root(ChainShape shape, CsExpression[] arguments) =>
        Cs.If(On, Cs.Body(Cs.Return(Call(
            RootBuilder.Name(shape),
            shape.Plan.Root == RootKind.Repeat ? [shape.SignatureText(0)] : [],
            arguments))));

    public static IEnumerable<CsStatement> Terminal(
        ChainShape shape,
        CsType carrier,
        Func<ChainShape, CsExpression, CsStatement[]> call)
    {
        var mode = shape.SizeOptimised;
        if (!mode.Mirrored)
        {
            return [Terminal(shape)];
        }

        var source = Cs.Id("source");
        if (mode.Terminal is not { } compact)
        {
            return mode.Guarded ? [When(ForeignList.NotOf(carrier, source), Delegated(shape))] : [];
        }

        var given = SiteBuilder.CarrierGiven("source", carrier, Given, call(compact, Cs.Id(Given)));
        return [Cs.If(On, mode.Guarded ? Cs.Body([given, .. Delegated(shape)]) : Cs.Body(given))];
    }

    private static CsStatement When(CsExpression test, params CsStatement[] returned) =>
        Cs.If(Cs.Binary(CsOperator.AndAlso, On, test), Cs.Body(returned));

    public static CsStatement Returned(ChainShape shape) => Cs.Return(Called(shape, Cs.Id("source")));

    public static CsExpression Called(ChainShape shape, CsExpression source)
    {
        var kind = shape.Plan.Terminal.Kind;
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        return Call(TerminalForms.Method(kind), TypeArguments(shape, kind), [source, .. arguments]);
    }

    private static IEnumerable<string> TypeArguments(ChainShape shape, TerminalKind kind)
    {
        if (TerminalForms.OverNumber(kind) || TerminalForms.Keys(kind))
        {
            return [];
        }

        var terminal = shape.Signature;
        var source = terminal.SourceElement ?? shape.ElementText(shape.TerminalIndex);
        return FormSignatures.Of(TerminalForms.Argument(kind)).TypeParameters.Count switch
        {
            0 => [source],
            1 => [source, Reductions.Accumulated(terminal)],
            _ => [source, terminal.Arguments[0].TypeText, terminal.ResultType],
        };
    }

    private static CsExpression Call(string method, IEnumerable<string> types, CsExpression[] arguments)
    {
        CsType[] written = [.. types.Select(TypeText.Parse)];
        var target = written.Length == 0
            ? ForeignList.Linq(method)
            : ForeignList.Linq(method) with { TypeArguments = new Values<CsType>(written) };
        return target.Call(arguments);
    }

    internal static CsExpression Read()
    {
        var value = NodeFactory.Out(NodeFactory.Declaration(Cs.Type("bool"), Value));
        var found = NodeFactory.TypeReference(Cs.Type("global::System.AppContext")).Member("TryGetSwitch")
            .Call(Cs.Literal(Switch), value);
        return Cs.Binary(CsOperator.AndAlso, found, Cs.Id(Value));
    }
}
