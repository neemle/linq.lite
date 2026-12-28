using System;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class TypeFormat
{
    private const string GlobalPrefix = "global::";

    private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
            | SymbolDisplayMiscellaneousOptions.ExpandNullable);

    public static string Text(ITypeSymbol type) => type.ToDisplayString(Format);

    public static bool IsKeyword(ITypeSymbol type) =>
        type.SpecialType != SpecialType.None && !Text(type).StartsWith(GlobalPrefix, StringComparison.Ordinal);
    public static string Marked(ITypeSymbol type, ITypeSymbol marked, string mark) => string.Concat(
        type.ToDisplayParts(Format)
            .Select(part => SymbolEqualityComparer.Default.Equals(part.Symbol, marked) ? mark : part.ToString()));
}
