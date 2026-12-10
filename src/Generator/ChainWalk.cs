using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal sealed class ChainWalk
{
    private ChainWalk(ExpressionSyntax root, ImmutableArray<InvocationExpressionSyntax> links, bool isWhole, bool isContinued)
    {
        Root = root;
        Links = links;
        IsWhole = isWhole;
        IsContinued = isContinued;
    }

    public ExpressionSyntax Root { get; }

    public ImmutableArray<InvocationExpressionSyntax> Links { get; }

    public bool IsWhole { get; }

    public bool IsContinued { get; }

    public static ChainWalk Of(InvocationExpressionSyntax end)
    {
        var continued = IsContinuedCall(end);
        var links = ImmutableArray.CreateBuilder<InvocationExpressionSyntax>();
        links.Add(end);
        var current = end;
        while (true)
        {
            if (Receiver(current) is not { } receiver)
            {
                links.Reverse();
                return new ChainWalk(current.Expression, links.ToImmutable(), false, continued);
            }

            if (receiver is InvocationExpressionSyntax next && IsOperatorCall(next))
            {
                links.Add(next);
                current = next;
                continue;
            }

            links.Reverse();
            return new ChainWalk(receiver, links.ToImmutable(), !IsConditionallyBound(receiver), continued);
        }
    }

    public static bool IsOperatorCall(InvocationExpressionSyntax call) =>
        call.Expression is MemberBindingExpressionSyntax or MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression }
        && LinkName.Of(call) is "Where" or "Select";

    public static InvocationExpressionSyntax? ConsumerOf(ExpressionSyntax expression) =>
        expression.Parent is MemberAccessExpressionSyntax member
        && member.Parent is InvocationExpressionSyntax outer
        && outer.Expression == member
        && Receiver(outer) == expression
            ? outer
            : null;

    private static bool IsContinuedCall(InvocationExpressionSyntax call) =>
        call.Parent is MemberAccessExpressionSyntax outer && outer.Expression == call;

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
