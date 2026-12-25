using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A type text with a pointer in it, int*[], is written in unsafe types only, also inside a collection or a cell type.
internal static class PointerElements
{
    private const char Pointer = '*';

    public static bool In(ChainPlan plan) =>
        plan.ElementType.Contains(Pointer)
        || plan.Collection?.Owner.Contains(Pointer) == true
        || plan.Opening?.Cell.Contains(Pointer) == true
        || plan.Stages.SelectMany(Texts).Any(text => text.Contains(Pointer))
        || plan.Terminal.SourceElement?.Contains(Pointer) == true
        || plan.Terminal.ResultType.Contains(Pointer)
        || plan.Terminal.Arguments.Any(argument => argument.TypeText.Contains(Pointer));

    public static CsTypeDeclaration Written(ChainPlan plan, CsTypeDeclaration type) =>
        In(plan) ? type with { Modifiers = new Values<string>([.. type.Modifiers, "unsafe"]) } : type;

    private static IEnumerable<string> Texts(Stage stage) =>
    [
        stage.ArgumentType,
        stage.ResultElementType,
        stage.Consumed ?? string.Empty,
        .. stage.TypeArguments,
        .. stage.Rest.Select(argument => argument.Type),
    ];
}
