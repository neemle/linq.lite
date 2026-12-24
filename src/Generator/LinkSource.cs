using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// The expression a call takes its sequence from: the receiver, or the argument of the first parameter in a static call.
internal static class LinkSource
{
    public static ExpressionSyntax? Of(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        MayBeStatic(call.Expression) && IsStatic(model, call, cancellationToken) ? Argument(call) : Receiver(call);

    public static bool IsConsumed(SemanticModel model, ExpressionSyntax source, CancellationToken cancellationToken) =>
        Consumer(source) is { } consumer
        && ReportSyntax.IsEnumerableCall(model, consumer, cancellationToken)
        && Of(model, consumer, cancellationToken) == source;

    public static ExpressionSyntax? Receiver(InvocationExpressionSyntax call) => call.Expression switch
    {
        MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } member =>
            member.Expression,
        SimpleNameSyntax name => name,
        _ => null,
    };

    public static ExpressionSyntax? Argument(InvocationExpressionSyntax call)
    {
        var arguments = call.ArgumentList.Arguments;
        var named = arguments.FirstOrDefault(argument => argument.NameColon?.Name.Identifier.ValueText
            is "source" or "first");
        return named is null && arguments.Count > 0 && arguments[0].NameColon is null
            ? arguments[0].Expression
            : named?.Expression;
    }

    public static ExpressionSyntax Operand(InvocationExpressionSyntax call, IMethodSymbol method)
    {
        var source = method.ReducedFrom is null ? Argument(call) : null;
        return call.ArgumentList.Arguments.First(argument => argument.Expression != source).Expression;
    }

    private static InvocationExpressionSyntax? Consumer(ExpressionSyntax source) => source.Parent switch
    {
        MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax outer } => outer,
        ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax outer } => outer,
        _ => null,
    };

    private static bool MayBeStatic(ExpressionSyntax callee) =>
        callee is SimpleNameSyntax
        || (callee is MemberAccessExpressionSyntax member
            && member.Expression is NameSyntax or MemberAccessExpressionSyntax);

    private static bool IsStatic(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method
        && LinqCall.IsStaticForm(method);
}
