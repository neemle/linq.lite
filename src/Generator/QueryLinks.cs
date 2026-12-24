using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// The links of a query in the order they run, when every one of them is a method of System.Linq.Enumerable.
internal static class QueryLinks
{
    public static IReadOnlyList<SyntaxNode>? Of(
        SemanticModel model,
        QueryExpressionSyntax query,
        CancellationToken cancellationToken)
    {
        var links = new List<SyntaxNode>();
        if (query.FromClause.Type is not null)
        {
            links.Add(query.FromClause);
        }

        Add(model, query.Body, links, cancellationToken);
        return links.Count > 0 && links.All(link => IsEnumerable(model, link, cancellationToken)) ? links : null;
    }

    // Whether the call gives its sequence to the first link of a query that is walked.
    public static bool Takes(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        call.Parent is FromClauseSyntax { Parent: QueryExpressionSyntax query } from && from.Expression == call
        && Of(model, query, cancellationToken) is not null;

    private static void Add(
        SemanticModel model,
        QueryBodySyntax body,
        List<SyntaxNode> links,
        CancellationToken cancellationToken)
    {
        foreach (var clause in body.Clauses)
        {
            if (clause is OrderByClauseSyntax order)
            {
                links.AddRange(order.Orderings);
            }
            else
            {
                links.Add(clause);
            }
        }

        if (body.SelectOrGroup is GroupClauseSyntax
            || LinkSymbol.Of(model, body.SelectOrGroup, cancellationToken) is not null)
        {
            links.Add(body.SelectOrGroup);
        }

        if (body.Continuation is { } continuation)
        {
            Add(model, continuation.Body, links, cancellationToken);
        }
    }

    private static bool IsEnumerable(SemanticModel model, SyntaxNode link, CancellationToken cancellationToken) =>
        LinkSymbol.Of(model, link, cancellationToken) is { } method && LinqCall.IsEnumerable(method.ContainingType);
}
