using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal sealed class ChainWalk
{
    private ChainWalk(ExpressionSyntax root, ImmutableArray<InvocationExpressionSyntax> links)
    {
        Root = root;
        Links = links;
    }

    public ExpressionSyntax Root { get; }

    public ImmutableArray<InvocationExpressionSyntax> Links { get; }

    public static ChainWalk? From(InvocationExpressionSyntax terminal)
    {
        if (terminal.Parent is MemberAccessExpressionSyntax outer && outer.Expression == terminal)
        {
            return null;
        }

        var links = ImmutableArray.CreateBuilder<InvocationExpressionSyntax>();
        links.Add(terminal);
        var current = terminal;
        while (true)
        {
            if (Receiver(current) is not { } receiver)
            {
                return null;
            }

            if (receiver is InvocationExpressionSyntax next && IsOperatorCall(next))
            {
                links.Add(next);
                current = next;
                continue;
            }

            links.Reverse();
            return IsConditionallyBound(receiver) ? null : new ChainWalk(receiver, links.ToImmutable());
        }
    }

    private static ExpressionSyntax? Receiver(InvocationExpressionSyntax call) =>
        call.Expression is MemberAccessExpressionSyntax member && member.IsKind(SyntaxKind.SimpleMemberAccessExpression)
            ? member.Expression
            : null;

    private static bool IsOperatorCall(InvocationExpressionSyntax call) =>
        call.Expression is MemberAccessExpressionSyntax member
        && member.IsKind(SyntaxKind.SimpleMemberAccessExpression)
        && member.Name.Identifier.Text is "Where" or "Select";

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
