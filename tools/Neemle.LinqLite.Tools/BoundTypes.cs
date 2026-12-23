using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

internal static class BoundTypes
{
    public static IReadOnlyList<BoundType> Read(CompilationUnitSyntax unit)
    {
        return unit.DescendantNodes(node => !IsBound(node))
            .Where(IsBound)
            .Cast<TypeDeclarationSyntax>()
            .Select(Describe)
            .ToList();
    }

    private static bool IsBound(SyntaxNode node)
    {
        return node is ClassDeclarationSyntax or InterfaceDeclarationSyntax or RecordDeclarationSyntax;
    }

    private static BoundType Describe(TypeDeclarationSyntax type)
    {
        var line = type.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        return new BoundType(type.Keyword.Text, type.Identifier.Text, line);
    }
}
