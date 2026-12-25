using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TerminalInterface
{
    public static string Name(ChainShape shape) => "IFused" + shape.Plan.Terminal.Kind;

    public static string Method(ChainShape shape) => shape.Plan.Terminal.Kind + shape.Suffix;

    // The interface as the carrier has it: an accumulator that is closed at the site has its own type there.
    public static CsType Type(ChainShape shape) => shape.Stepped ? SteppedForm.Type(shape) : Of(shape, Bound(shape));

    public static CsType Called(ChainShape shape) => Of(shape, Free(shape));

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (shape.ThroughInterface && (!shape.Stepped || SteppedForm.Declares(shape)))
        {
            yield return Declaration(shape);
        }

        if (shape.Stepped && !shape.Pulled && !shape.Steps && shape.Upstream is null)
        {
            yield return SteppedForm.EndDeclaration(shape);
        }
    }

    private static CsTypeDeclaration Declaration(ChainShape shape)
    {
        if (shape.Stepped)
        {
            return SteppedForm.Declaration(shape);
        }

        var type = Cs.Document(Emitter.Version).Interface(Name(shape)).Modifier("file");
        foreach (var parameter in Element(shape).Concat(Free(shape)))
        {
            type = type.Generic(parameter);
        }

        type = Declared(type, shape);
        type = shape.SizeOptimised.Terminal is { } compact ? Declared(type, compact) : type;
        return type.End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Declared(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var method = type.Method(TypeText.Parse(shape.Signature.ResultType), Method(shape));
        foreach (var argument in shape.Signature.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.End();
    }

    private static CsType Of(ChainShape shape, IEnumerable<string> accumulated)
    {
        CsType[] arguments = [.. Element(shape).Concat(accumulated).Select(TypeText.Parse)];
        return arguments.Length > 0 ? Cs.Generic(Name(shape), arguments) : Cs.Type(Name(shape));
    }

    private static IEnumerable<string> Element(ChainShape shape) =>
        TerminalForms.InterfaceNamesElement(shape.Plan.Terminal.Kind) ? [shape.SignatureText(shape.TerminalIndex)] : [];

    private static IEnumerable<string> Free(ChainShape shape) => shape.Declared is null
        ? []
        : FormSignatures.Of(TerminalForms.Argument(shape.Plan.Terminal.Kind)).TypeParameters;

    // A key or selected value is accumulated by what its delegate returns, a seeded fold by its seed.
    private static IEnumerable<string> Bound(ChainShape shape) => shape.Plan.Terminal.Arguments
        .Take(1)
        .Select(_ => Reductions.Accumulated(shape.Plan.Terminal))
        .Append(shape.Plan.Terminal.ResultType)
        .Take(Free(shape).Count());
}
