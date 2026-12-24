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

    public static CsStatement Returned(ChainShape shape, int stage) => Cs.Return(
        Called(shape, stage, Cs.Id(shape.SourceName(stage)), Cs.Id(shape.ArgumentName(stage))));

    public static CsExpression Called(ChainShape shape, int stage, CsExpression source, CsExpression argument)
    {
        var op = shape.Plan.Stages[stage].Operator;
        var input = shape.SignatureText(stage);
        string[] types = OperatorTraits.Maps(op) ? [input, shape.SignatureText(stage + 1)] : [input];
        return Call(OperatorTraits.Method(op), types, [source, argument]);
    }

    public static CsStatement Terminal(ChainShape shape) => Standing(Returned(shape));

    public static CsStatement Returned(ChainShape shape) => Cs.Return(Called(shape, Cs.Id("source")));

    public static CsExpression Called(ChainShape shape, CsExpression source)
    {
        var kind = shape.Plan.Terminal.Kind;
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        return Call(TerminalForms.Method(kind), TypeArguments(shape, kind), [source, .. arguments]);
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

    private static CsExpression Call(string method, IEnumerable<string> types, CsExpression[] arguments)
    {
        var target = ForeignList.Linq(method) with
        {
            TypeArguments = new Values<CsType>([.. types.Select(TypeText.Parse)]),
        };
        return target.Call(arguments);
    }

    private static CsExpression Read()
    {
        var value = NodeFactory.Out(NodeFactory.Declaration(Cs.Type("bool"), Value));
        var found = NodeFactory.TypeReference(Cs.Type("global::System.AppContext")).Member("TryGetSwitch")
            .Call(Cs.Literal(Switch), value);
        return Cs.Binary(CsOperator.AndAlso, found, Cs.Id(Value));
    }
}
