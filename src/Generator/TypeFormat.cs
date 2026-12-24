using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class TypeFormat
{
    private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
            | SymbolDisplayMiscellaneousOptions.ExpandNullable);

    public static string Text(ITypeSymbol type) => type.ToDisplayString(Format);

    public static string Marked(ITypeSymbol type, ITypeSymbol marked, string mark) => string.Concat(
        type.ToDisplayParts(Format)
            .Select(part => SymbolEqualityComparer.Default.Equals(part.Symbol, marked) ? mark : part.ToString()));
}
