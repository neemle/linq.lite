using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace LinqLite.Generator;

// SPIKE: the lambda written at a Where or Select call, when its body can be written into the loop.
internal static class LambdaInlining
{
    public static InlinedLambda? Of(
        SemanticModel model,
        SyntaxNode link,
        Stage stage,
        int position,
        CancellationToken cancellationToken)
    {
        if (stage is not { Viewed: false, Operator: OperatorKind.Where or OperatorKind.Select }
            || link is not InvocationExpressionSyntax call
            || call.ArgumentList.Arguments.LastOrDefault()?.Expression is not LambdaExpressionSyntax written
            || written.ExpressionBody is null)
        {
            return null;
        }

        if (model.GetOperation(written, cancellationToken) is not IAnonymousFunctionOperation lambda
            || Returned(lambda) is not { } returned)
        {
            return null;
        }

        var name = "inlined" + position;
        var transcript = new LambdaTranscript(model.Compilation, lambda.Symbol.Parameters[0], name);
        return transcript.Write(returned) is { } body ? new InlinedLambda(name, body) : null;
    }

    // One value parameter, no await, no ref return.
    private static IOperation? Returned(IAnonymousFunctionOperation lambda) =>
        lambda.Symbol is { IsAsync: false, ReturnsByRef: false, ReturnsByRefReadonly: false, Parameters.Length: 1 }
        && lambda.Symbol.Parameters[0].RefKind == RefKind.None
        && lambda.Body.Operations.FirstOrDefault() is IReturnOperation returning
            ? returning.ReturnedValue
            : null;
}
