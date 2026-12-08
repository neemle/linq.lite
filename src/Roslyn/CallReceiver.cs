using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

/// <summary>The receiver of a call of a LINQ operator: the expression before the dot of an extension call, or the first argument of a call written as a static call; null when there is none.</summary>
public static class CallReceiver
{
    public static ExpressionSyntax? Of(InvocationExpressionSyntax call, IMethodSymbol method) =>
        method.ReducedFrom != null && call.Expression is MemberAccessExpressionSyntax access ? access.Expression : method.ReducedFrom == null && call.ArgumentList.Arguments.Count > 0 ? call.ArgumentList.Arguments[0].Expression : null;
}
