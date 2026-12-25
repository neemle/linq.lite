using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// The method name of a link: of the invocation, or the one the compiler lowers a query clause to.
internal static class LinkName
{
    public static string Of(SyntaxNode link) => link switch
    {
        InvocationExpressionSyntax call => Of(call),
        QueryClauseSyntax clause => Of(clause),
        SelectClauseSyntax => "Select",
        GroupClauseSyntax => "GroupBy",
        OrderingSyntax ordering => Of(ordering),
        _ => string.Empty,
    };

    public static string Of(InvocationExpressionSyntax call) => call.Expression switch
    {
        MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
        SimpleNameSyntax name => name.Identifier.ValueText,
        _ => string.Empty,
    };

    private static string Of(QueryClauseSyntax clause) => clause switch
    {
        WhereClauseSyntax => "Where",
        LetClauseSyntax => "Select",
        FromClauseSyntax { Parent: QueryExpressionSyntax } => "Cast",
        FromClauseSyntax => "SelectMany",
        JoinClauseSyntax join => join.Into is null ? "Join" : "GroupJoin",
        _ => string.Empty,
    };

    private static string Of(OrderingSyntax ordering)
    {
        var first = ordering.Parent is OrderByClauseSyntax clause && clause.Orderings.First() == ordering;
        var descending = ordering.AscendingOrDescendingKeyword.IsKind(SyntaxKind.DescendingKeyword);
        return (first ? "OrderBy" : "ThenBy") + (descending ? "Descending" : string.Empty);
    }
}
