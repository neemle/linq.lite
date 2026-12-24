using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TerminalInterface
{
    public static string Name(ChainShape shape) => "IFused" + shape.Plan.Terminal.Kind;

    public static string Method(ChainShape shape) => shape.Plan.Terminal.Kind + shape.Suffix;

    public static CsType Type(ChainShape shape) => shape.Stepped ? SteppedForm.Type(shape)
        : IsGeneric(shape) ? Cs.Generic(Name(shape), TypeText.Parse(shape.SignatureText(shape.TerminalIndex)))
        : Cs.Type(Name(shape));

    public static CsTypeDeclaration Declaration(ChainShape shape)
    {
        if (shape.Stepped)
        {
            return SteppedForm.Declaration(shape);
        }

        var type = Cs.Document(Emitter.Version).Interface(Name(shape)).Modifier("file");
        if (IsGeneric(shape))
        {
            type = type.Generic(shape.SignatureText(shape.TerminalIndex));
        }

        type = Declared(type, shape);
        type = shape.SizeOptimised.Terminal is { } compact ? Declared(type, compact) : type;
        return type.End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Declared(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var method = type.Method(TypeText.Parse(shape.Plan.Terminal.ResultType), Method(shape));
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.End();
    }

    private static bool IsGeneric(ChainShape shape) => TerminalForms.InterfaceNamesElement(shape.Plan.Terminal.Kind);
}
