using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// A root typed IEnumerable<T> that a cast, an as or AsEnumerable makes of a T[] or a List<T> of the same T.
internal static class ProvenSource
{
    public static PlanRoot? Of(SemanticModel model, ExpressionSyntax root, CancellationToken cancellationToken)
    {
        if (Element(model.GetTypeInfo(root, cancellationToken).Type) is not { } element)
        {
            return null;
        }

        var source = root;
        while (Operand(model, source, cancellationToken) is { } operand)
        {
            source = ReportSyntax.Unparenthesized(operand);
            var type = model.GetTypeInfo(source, cancellationToken).Type;
            var proven = PlanRoot.Of(type, model.Compilation);
            if (!SymbolEqualityComparer.Default.Equals(proven?.Element ?? Element(type), element))
            {
                return null;
            }

            if (proven is not null)
            {
                return proven with { Element = element };
            }
        }

        return null;
    }

    private static ITypeSymbol? Element(ITypeSymbol? type) => type is INamedTypeSymbol
    {
        OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T
    } sequence
        ? sequence.TypeArguments[0]
        : null;

    private static ExpressionSyntax? Operand(
        SemanticModel model,
        ExpressionSyntax expression,
        CancellationToken cancellationToken) => expression switch
        {
            CastExpressionSyntax cast => cast.Expression,
            BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AsExpression } converted => converted.Left,
            PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } kept =>
                kept.Operand,
            InvocationExpressionSyntax call => Passed(model, call, cancellationToken),
            _ => null,
        };

    private static ExpressionSyntax? Passed(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken)
    {
        if (model.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol { Name: "AsEnumerable" } method
            || !LinqCall.IsEnumerable(method.ContainingType))
        {
            return null;
        }

        return method.ReducedFrom is null
            ? call.ArgumentList.Arguments.Single().Expression
            : (call.Expression as MemberAccessExpressionSyntax)?.Expression;
    }
}
