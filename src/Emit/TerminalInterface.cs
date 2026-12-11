using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TerminalInterface
{
    public static string Name(ChainShape shape) => "IFused" + shape.Plan.Terminal.Kind;

    public static string Method(ChainShape shape) => shape.Plan.Terminal.Kind.ToString();

    public static CsType Type(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.ToList
        ? Cs.Generic(Name(shape), TypeText.Parse(shape.SignatureText(shape.TerminalIndex)))
        : Cs.Type(Name(shape));

    public static CsTypeDeclaration Declaration(ChainShape shape)
    {
        var type = Cs.Document(Emitter.Version).Interface(Name(shape)).Modifier("file");
        if (shape.Plan.Terminal.Kind == TerminalKind.ToList)
        {
            type = type.Generic(shape.SignatureText(shape.TerminalIndex));
        }

        return type.Method(TypeText.Parse(shape.Plan.Terminal.ResultType), Method(shape)).End().End().Build().Types[0];
    }
}
