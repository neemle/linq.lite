using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// A link is an invocation, or, when queries are walked, a clause of a query.
internal sealed class ChainWalk
{
    private static readonly Dictionary<string, ArgumentKind> Operators = new(StringComparer.Ordinal)
    {
        { nameof(OperatorKind.Where), ArgumentKind.Delegate },
        { nameof(OperatorKind.Select), ArgumentKind.Delegate },
        { nameof(OperatorKind.Skip), ArgumentKind.Count },
        { nameof(OperatorKind.Take), ArgumentKind.Count },
        { nameof(OperatorKind.Append), ArgumentKind.Item },
        { nameof(OperatorKind.Prepend), ArgumentKind.Item },
        { nameof(OperatorKind.Concat), ArgumentKind.Sequence },
    };

    private ChainWalk(ExpressionSyntax root, ImmutableArray<SyntaxNode> links, bool isWhole)
    {
        Root = root;
        Links = links;
        IsWhole = isWhole;
    }

    public ExpressionSyntax Root { get; }

    public ImmutableArray<SyntaxNode> Links { get; }

    public bool IsWhole { get; }

    public bool HasClauses => Links.Any(link => link is not InvocationExpressionSyntax);

    public static ChainWalk Of(
        SemanticModel model,
        InvocationExpressionSyntax end,
        CancellationToken cancellationToken,
        bool queries = false)
    {
        var links = new List<SyntaxNode> { end };
        var source = LinkSource.Of(model, end, cancellationToken);
        return Walked(model, links, source, end.Expression, queries, cancellationToken);
    }

    // The walk of a chain that ends with a query no call consumes.
    public static ChainWalk Of(
        SemanticModel model,
        QueryExpressionSyntax end,
        IReadOnlyList<SyntaxNode> clauses,
        CancellationToken cancellationToken)
    {
        var links = clauses.Reverse().ToList();
        return Walked(model, links, end.FromClause.Expression, end, true, cancellationToken);
    }

    // AsEnumerable over the element it is given hands on its argument: a chain runs through it.
    private static ExpressionSyntax Through(
        SemanticModel model,
        ExpressionSyntax source,
        CancellationToken cancellationToken)
    {
        var current = source;
        while (current is InvocationExpressionSyntax call
            && ProvenSource.Passed(model, call, cancellationToken) is { } passed
            && SymbolEqualityComparer.Default.Equals(
                model.GetTypeInfo(call, cancellationToken).Type,
                model.GetTypeInfo(passed, cancellationToken).Type))
        {
            current = ReportSyntax.Unparenthesized(passed);
        }

        return current;
    }

    public static bool IsOperatorCall(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        call.Expression is MemberBindingExpressionSyntax or SimpleNameSyntax
            or MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression }
        && (Operators.TryGetValue(LinkName.Of(call), out var argument)
            ? (argument == ArgumentKind.Delegate && call.Expression is not SimpleNameSyntax)
                || ReportSyntax.IsEnumerableCall(model, call, cancellationToken)
            : LaterCalls.Named(LinkName.Of(call)) && IsLaterCall(model, call, cancellationToken));

    private static bool IsLaterCall(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        LinqCall.Bind(model.GetSymbolInfo(call, cancellationToken).Symbol as IMethodSymbol) is { Operator: { } op }
        && OperatorTraits.Later(op);

    // The links arrive from the end of the chain toward its source.
    private static ChainWalk Walked(
        SemanticModel model,
        List<SyntaxNode> links,
        ExpressionSyntax? source,
        ExpressionSyntax last,
        bool queries,
        CancellationToken cancellationToken)
    {
        while (source is not null)
        {
            if (Through(model, source, cancellationToken) is InvocationExpressionSyntax next
                && IsOperatorCall(model, next, cancellationToken))
            {
                links.Add(next);
                last = next.Expression;
                source = LinkSource.Of(model, next, cancellationToken);
            }
            else if (queries && ReportSyntax.Unparenthesized(source) is QueryExpressionSyntax query
                && QueryLinks.Of(model, query, cancellationToken) is { } clauses)
            {
                links.AddRange(clauses.Reverse());
                last = query;
                source = query.FromClause.Expression;
            }
            else
            {
                return new ChainWalk(source, Ordered(links), true);
            }
        }

        return new ChainWalk(last, Ordered(links), false);
    }

    private static ImmutableArray<SyntaxNode> Ordered(List<SyntaxNode> links)
    {
        links.Reverse();
        return [.. links];
    }
}
