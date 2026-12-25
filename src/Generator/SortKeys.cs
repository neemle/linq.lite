using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// The kind of a quiet key; a string stays out, as comparing each neighbour again costs more than the delegate saves.
internal static class SortKeys
{
    public static SortKey Of(ITypeSymbol type) => type is INamedTypeSymbol { EnumUnderlyingType: { } under }
        ? Word(under.SpecialType)
        : type.SpecialType switch
        {
            SpecialType.System_DateTime => SortKey.Time,
            SpecialType.System_Double => SortKey.Real,
            SpecialType.System_Decimal => SortKey.Money,
            SpecialType.None => Named(type.Name),
            _ => Word(type.SpecialType),
        };

    // Whether a key sorted packed with its index has a sign bit to flip.
    public static bool IsNarrowSigned(ITypeSymbol type) =>
        (type is INamedTypeSymbol { EnumUnderlyingType: { } under } ? under : type).SpecialType
            is SpecialType.System_SByte or SpecialType.System_Int16 or SpecialType.System_Int32;

    private static SortKey Word(SpecialType type) => type switch
    {
        SpecialType.System_Int64 => SortKey.Signed,
        SpecialType.System_UInt64 => SortKey.Unsigned,
        _ => SortKey.None,
    };

    // Asked of a quiet type only, so a name here is the type of the core library.
    private static SortKey Named(string name) => name switch
    {
        "TimeSpan" => SortKey.Span,
        "TimeOnly" => SortKey.Time,
        "DateTimeOffset" => SortKey.Offset,
        _ => SortKey.None,
    };
}
