using System.Collections.Generic;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// The key and element types whose Equals, GetHashCode and CompareTo nobody can observe.
internal static class QuietTypes
{
    private static readonly HashSet<string> Named = ["Int128", "UInt128", "Guid", "DateTimeOffset", "TimeSpan",
        "DateOnly", "TimeOnly", "Half"];

    private static readonly Dictionary<SpecialType, QuietWidth> Special = new()
    {
        { SpecialType.System_Boolean, QuietWidth.Bits8 },
        { SpecialType.System_Byte, QuietWidth.Bits8 },
        { SpecialType.System_SByte, QuietWidth.Bits8 },
        { SpecialType.System_Char, QuietWidth.Bits16 },
        { SpecialType.System_Int16, QuietWidth.Bits16 },
        { SpecialType.System_UInt16, QuietWidth.Bits16 },
        { SpecialType.System_Int32, QuietWidth.Bits32 },
        { SpecialType.System_UInt32, QuietWidth.Bits32 },
        { SpecialType.System_Int64, QuietWidth.Bits64 },
        { SpecialType.System_UInt64, QuietWidth.Bits64 },
        { SpecialType.System_IntPtr, QuietWidth.Bits64 },
        { SpecialType.System_UIntPtr, QuietWidth.Bits64 },
        { SpecialType.System_DateTime, QuietWidth.Bits64 },
        { SpecialType.System_Single, QuietWidth.Wide },
        { SpecialType.System_Double, QuietWidth.Wide },
        { SpecialType.System_Decimal, QuietWidth.Wide },
        { SpecialType.System_String, QuietWidth.Wide },
    };

    public static bool IsQuiet(ITypeSymbol type, Compilation compilation) =>
        Special.ContainsKey(type.SpecialType)
        || type.TypeKind == TypeKind.Enum
        || (type is INamedTypeSymbol named && (IsOfTheCore(named, compilation) || IsQuietShell(named, compilation)));

    public static QuietWidth Width(ITypeSymbol type, Compilation compilation)
    {
        var read = type is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } under } ? under : type;
        return Special.TryGetValue(read.SpecialType, out var width) ? width
            : read.Name == "TimeSpan" && IsQuiet(read, compilation) ? QuietWidth.Bits64
            : QuietWidth.Wide;
    }

    private static bool IsOfTheCore(INamedTypeSymbol type, Compilation compilation) =>
        type.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true }
        && type.ContainingType is null
        && Named.Contains(type.Name)
        && SymbolEqualityComparer.Default.Equals(
            type.ContainingAssembly, compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly);

    private static bool IsQuietShell(INamedTypeSymbol type, Compilation compilation) =>
        type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T || IsValueTuple(type)
            ? type.TypeArguments.All(argument => IsQuiet(argument, compilation))
            : false;

    private static bool IsValueTuple(INamedTypeSymbol type) =>
        type.IsTupleType && type.TupleElements.Length is >= 1 and <= 7;
}
