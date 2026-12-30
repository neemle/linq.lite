using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Over an empty array a large element is answered by the same call: a second return holds one more copy of it.
internal static class AbsentCarrier
{
    private const string Value = "Value";

    private const string Or = "Or";

    private const string Source = "source";

    public static bool Applies(ChainShape shape) => InterfaceCall.ReturnsElement(shape)
        && TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.ElementOrDefault
        && EmptyArray.Applies(shape)
        && !shape.TakesReturned;

    // Spelled as a call: a conditional in place adds a stack slot to the first tier, an `if` a second return value.
    public static CsStatement Taken(ChainShape shape, CsExpression source, string name)
    {
        var taken = NodeFactory.TypeReference(Type(shape)).Member(Or).Call(source);
        return Cs.Local(TerminalInterface.Called(shape), name, taken);
    }

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (!Applies(shape))
        {
            yield break;
        }

        var found = NodeFactory.As(TerminalInterface.Called(shape), Cs.Id(Source));
        var type = Cs.Document(Emitter.Version).Class(Name(shape)).Modifier("file").Sealed();
        type = TerminalInterface.Parameters(shape).Aggregate(type, (header, parameter) => header.Generic(parameter))
            .Base(TerminalInterface.Called(shape))
            .Field(Type(shape), Value).Internal().Static().ReadOnly()
            .Initialize(NodeFactory.New(Type(shape))).End()
            .Method(TerminalInterface.Called(shape), Or).Internal().Static()
            .Attribute(SiteBuilder.Inlined())
            .Parameter(Cs.Type("object"), Source)
            .Body(Cs.Return(Cs.Binary(CsOperator.Coalesce, found, Cs.Id(Value))))
            .End();
        type = Answering(type, shape);
        type = shape.SizeOptimised.Terminal is { } compact ? Answering(type, compact) : type;
        yield return type.End().Build().Types[0];
    }

    private static string Name(ChainShape shape) => "Absent" + shape.Plan.Terminal.Kind;

    private static CsType Type(ChainShape shape) =>
        Cs.Generic(Name(shape), [.. TerminalInterface.Parameters(shape).Select(TypeText.Parse)]);

    private static TypeBuilder<FileBuilder> Answering(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var method = type.Method(TypeText.Parse(shape.Signature.ResultType), TerminalInterface.Method(shape))
            .Public();
        foreach (var argument in shape.Signature.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        var answer = TerminalForms.Fallback(shape.Plan.Terminal) is null
            ? Nothing.Answered(shape.Signature)
            : Cs.Return(TerminalExit.Defaulted(shape));
        return method.Body(
        [
            .. shape.CheckedArguments.Select(argument => ArgumentChecks.Rejected(argument.Name)),
            answer,
        ]).End();
    }
}
