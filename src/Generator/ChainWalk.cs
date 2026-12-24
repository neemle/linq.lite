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
            if (Receiver(current) is not { } receiver)
            {
                links.Reverse();
                return new ChainWalk(current.Expression, links.ToImmutable(), false);
            }

            if (receiver is InvocationExpressionSyntax next && IsOperatorCall(model, next, cancellationToken))
            {
                links.Add(next);
                current = next;
                continue;
            }

            links.Reverse();
            return new ChainWalk(receiver, links.ToImmutable(), !IsConditionallyBound(receiver));
        }
    }

    public static bool IsOperatorCall(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        call.Expression is MemberBindingExpressionSyntax
            or MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression }
        && Operators.TryGetValue(LinkName.Of(call), out var argument)
        && (argument == ArgumentKind.Delegate || ReportSyntax.IsEnumerableCall(model, call, cancellationToken));

    public static InvocationExpressionSyntax? ConsumerOf(ExpressionSyntax expression) =>
        expression.Parent is MemberAccessExpressionSyntax member
        && member.Parent is InvocationExpressionSyntax outer
        && outer.Expression == member
        && Receiver(outer) == expression
            ? outer
            : null;

    private static ExpressionSyntax? Receiver(InvocationExpressionSyntax call) =>
        call.Expression is MemberAccessExpressionSyntax member && member.IsKind(SyntaxKind.SimpleMemberAccessExpression)
            ? member.Expression
            : null;

    private static bool IsConditionallyBound(ExpressionSyntax expression)
    {
        var current = expression;
        while (true)
        {
            switch (current)
            {
                case MemberBindingExpressionSyntax or ElementBindingExpressionSyntax:
                    return true;
                case InvocationExpressionSyntax invocation:
                    current = invocation.Expression;
                    break;
                case MemberAccessExpressionSyntax member:
                    current = member.Expression;
                    break;
                case ElementAccessExpressionSyntax element:
                    current = element.Expression;
                    break;
                default:
                    return false;
            }
        }
    }
}
