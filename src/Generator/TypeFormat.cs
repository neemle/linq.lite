using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class TypeFormat
{
    private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
            | SymbolDisplayMiscellaneousOptions.ExpandNullable);

    public static string Text(ITypeSymbol type) => type.ToDisplayString(Format);
}
