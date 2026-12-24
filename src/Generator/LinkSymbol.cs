using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// The method a link calls; null for a clause the compiler elides.
internal static class LinkSymbol
{
    public static IMethodSymbol? Of(SemanticModel model, SyntaxNode link, CancellationToken cancellationToken) =>
        (link switch
        {
            FromClauseSyntax { Parent: QueryExpressionSyntax } first =>
                model.GetQueryClauseInfo(first, cancellationToken).CastInfo.Symbol,
            QueryClauseSyntax clause => model.GetQueryClauseInfo(clause, cancellationToken).OperationInfo.Symbol,
            SelectClauseSyntax select => model.GetSymbolInfo(select, cancellationToken).Symbol,
            GroupClauseSyntax group => model.GetSymbolInfo(group, cancellationToken).Symbol,
            OrderingSyntax ordering => model.GetSymbolInfo(ordering, cancellationToken).Symbol,
            _ => model.GetSymbolInfo(link, cancellationToken).Symbol,
        }) as IMethodSymbol;
}
