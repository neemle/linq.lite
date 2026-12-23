using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Integration.Tests;

internal static class GeneratedDocuments
{
    public static List<(string Namespace, string Name)> FileLocalTypes(string source) =>
    [
        .. Root(source).DescendantNodes().OfType<BaseTypeDeclarationSyntax>()
            .Where(type => type.Parent is BaseNamespaceDeclarationSyntax
                && type.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.FileKeyword)))
            .Select(type => (((BaseNamespaceDeclarationSyntax)type.Parent!).Name.ToString(), type.Identifier.Text))
            .Where(type => !IsTheAttribute(type)),
    ];

    public static List<string> Namespaces(string source) =>
    [
        .. Root(source).DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>()
            .Select(declaration => declaration.Name.ToString())
            .Where(name => name != LocationAttribute.Namespace),
    ];

    public static NamespaceDeclarationSyntax Generated(string source) =>
        Root(source).DescendantNodes().OfType<NamespaceDeclarationSyntax>()
            .Single(declaration => declaration.Name.ToString() != LocationAttribute.Namespace);

    public static string Stem(string name) => name["LinqLite.".Length..^".g.cs".Length].Replace('.', '_');

    private static bool IsTheAttribute((string Namespace, string Name) type) =>
        type.Namespace == LocationAttribute.Namespace && type.Name == LocationAttribute.Name;

    private static SyntaxNode Root(string source) =>
        CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();
}
