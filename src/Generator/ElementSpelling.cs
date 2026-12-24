using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// A nullable annotation or a tuple name changes the text of an element type and not the type System.Linq sees.
internal static class ElementSpelling
{
    public static bool IsSame(Compilation compilation, ITypeSymbol one, ITypeSymbol other) =>
        compilation.ClassifyCommonConversion(one, other).IsIdentity;

    public static string? Respelled(PlanTypes types, ITypeSymbol read, ITypeSymbol made)
    {
        var text = types.Text(read);
        return text == types.Text(made) ? null : text;
    }
}
