using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

internal static class FunctionNames
{
    public const string TopLevel = "<top-level statements>";

    public static string Of(SyntaxNode function)
    {
        var types = function.Ancestors()
            .OfType<BaseTypeDeclarationSyntax>()
            .Reverse()
            .Select(type => type.Identifier.Text);
        return string.Join('.', types.Append(Member(function)));
    }

    private static string Member(SyntaxNode node)
    {
        return node switch
        {
            MethodDeclarationSyntax method => method.Identifier.Text,
            ConstructorDeclarationSyntax => ".ctor",
            DestructorDeclarationSyntax => ".dtor",
            OperatorDeclarationSyntax declared => $"operator {declared.OperatorToken.Text}",
            ConversionOperatorDeclarationSyntax conversion => $"operator {conversion.Type}",
            AccessorDeclarationSyntax accessor => $"{Owner(accessor)}.{accessor.Keyword.Text}",
            PropertyDeclarationSyntax property => $"{property.Identifier.Text}.get",
            IndexerDeclarationSyntax => "this[].get",
            LocalFunctionStatementSyntax local => $"{Container(local)}.{local.Identifier.Text}",
            _ => TopLevel,
        };
    }

    private static string Owner(AccessorDeclarationSyntax accessor)
    {
        return accessor.Parent?.Parent switch
        {
            PropertyDeclarationSyntax property => property.Identifier.Text,
            EventDeclarationSyntax declared => declared.Identifier.Text,
            _ => "this[]",
        };
    }

    private static string Container(LocalFunctionStatementSyntax local)
    {
        var outer = local.Ancestors().FirstOrDefault(FunctionKinds.IsFunction);
        return outer is null ? TopLevel : Member(outer);
    }
}
