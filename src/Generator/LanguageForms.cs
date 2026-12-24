using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace LinqLite.Generator;

internal static class LanguageForms
{
    private const string Attribute = LocationAttribute.Namespace + "." + LocationAttribute.Name;

    public static LanguageForm Of(Compilation compilation) =>
        ((CSharpCompilation)compilation).LanguageVersion >= LanguageVersion.CSharp11 ? LanguageForm.Current
        : Declared(compilation) is null ? LanguageForm.Older
        : LanguageForm.OlderWithAttribute;

    // Before C# 11 the attribute is one type of the compilation, so another one of that name has to fit.
    public static bool TakesAttribute(Compilation compilation) =>
        ((CSharpCompilation)compilation).LanguageVersion < LanguageVersion.CSharp11
        && Declared(compilation) is { } declared
        && !declared.InstanceConstructors.Any(IsForData);

    private static INamedTypeSymbol? Declared(Compilation compilation) =>
        compilation.GetTypeByMetadataName(Attribute) is { } type
        && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly)
            ? type
            : null;

    private static bool IsForData(IMethodSymbol constructor) =>
        constructor.Parameters is
            [{ Type.SpecialType: SpecialType.System_Int32 }, { Type.SpecialType: SpecialType.System_String }];
}
