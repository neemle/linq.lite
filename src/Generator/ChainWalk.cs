using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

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

    private ChainWalk(ExpressionSyntax root, ImmutableArray<InvocationExpressionSyntax> links, bool isWhole)
    {
        Root = root;
        Links = links;
        IsWhole = isWhole;
    }

    public ExpressionSyntax Root { get; }

    public ImmutableArray<InvocationExpressionSyntax> Links { get; }

    public bool IsWhole { get; }

    public static ChainWalk Of(SemanticModel model, InvocationExpressionSyntax end, CancellationToken cancellationToken)
    {
        var links = ImmutableArray.CreateBuilder<InvocationExpressionSyntax>();
        links.Add(end);
        var current = end;
        while (true)
        {
            if (LinkSource.Of(model, current, cancellationToken) is not { } source)
            {
                links.Reverse();
                return new ChainWalk(current.Expression, links.ToImmutable(), false);
            }

            if (Through(model, source, cancellationToken) is InvocationExpressionSyntax next
                && IsOperatorCall(model, next, cancellationToken))
            {
                links.Add(next);
                current = next;
                continue;
            }

            links.Reverse();
            return new ChainWalk(source, links.ToImmutable(), true);
        }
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
        && Operators.TryGetValue(LinkName.Of(call), out var argument)
        && ((argument == ArgumentKind.Delegate && call.Expression is not SimpleNameSyntax)
            || ReportSyntax.IsEnumerableCall(model, call, cancellationToken));
}
