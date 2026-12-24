using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// With the size-optimised System.Linq on, an intercepted call is System.Linq's own call; no carrier is ever made.
internal static class StandDown
{
    private const string TypeName = "Mode";

    private const string PropertyName = "IsSizeOptimized";

    private const string Switch = "System.Linq.Enumerable.IsSizeOptimized";

    private const string Value = "on";

    public static CsTypeDeclaration Declaration() =>
        Cs.Document(Emitter.Version).Class(TypeName).Modifier("file").Static()
            .Property(Cs.Type("bool"), PropertyName)
            .Attribute(Cs.Attribute(
                Cs.Type("global::System.Diagnostics.CodeAnalysis.FeatureSwitchDefinitionAttribute"),
                Cs.Arg(Cs.Literal(Switch))))
            .Internal().Static().Get().Initialize(Read()).End()
            .End().Build().Types[0];

    public static CsStatement Link(ChainShape shape, int stage) => Standing(Returned(shape, stage));

    public static CsStatement Returned(ChainShape shape, int stage)
    {
        var op = shape.Plan.Stages[stage].Operator;
        var input = shape.SignatureText(stage);
        string[] types = OperatorTraits.Maps(op) ? [input, shape.SignatureText(stage + 1)] : [input];
        var passed = new[] { shape.SourceName(stage), shape.ArgumentName(stage) };
        return Return(OperatorTraits.Method(op), types, [.. passed.Select(name => Cs.Id(name))]);
    }

    public static CsStatement Root(ChainShape shape, CsExpression[] arguments) =>
        Standing(Return(
            RootBuilder.Name(shape),
            shape.Plan.Root == RootKind.Repeat ? [shape.SignatureText(0)] : [],
            arguments));

    public static CsStatement Terminal(ChainShape shape) => Standing(Returned(shape));

    public static CsStatement Returned(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        return Return(TerminalForms.Method(kind), TypeArguments(shape, kind), [Cs.Id("source"), .. arguments]);
    }

    private static IEnumerable<string> TypeArguments(ChainShape shape, TerminalKind kind)
    {
        if (TerminalForms.OverInt(kind))
        {
            return [];
        }

        var terminal = shape.Signature;
        var source = terminal.SourceElement ?? shape.ElementText(shape.TerminalIndex);
        return FormSignatures.Of(TerminalForms.Argument(kind)).TypeParameters.Count switch
        {
            0 => [source],
            1 => [source, terminal.Arguments[0].TypeText],
            _ => [source, terminal.Arguments[0].TypeText, terminal.ResultType],
        };
    }

    private static CsStatement Standing(CsStatement returned) =>
        Cs.If(Cs.Id(TypeName).Member(PropertyName), Cs.Body(returned));

    private static CsStatement Return(string method, IEnumerable<string> types, CsExpression[] arguments)
    {
        var target = ForeignList.Linq(method) with
        {
            TypeArguments = new Values<CsType>([.. types.Select(TypeText.Parse)]),
        };
        return Cs.Return(target.Call(arguments));
    }

    private static CsExpression Read()
    {
        var value = NodeFactory.Out(NodeFactory.Declaration(Cs.Type("bool"), Value));
        var found = NodeFactory.TypeReference(Cs.Type("global::System.AppContext")).Member("TryGetSwitch")
            .Call(Cs.Literal(Switch), value);
        return Cs.Binary(CsOperator.AndAlso, found, Cs.Id(Value));
    }
}
