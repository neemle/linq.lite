using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace LinqLite.Generator;

internal static class ExpressionTreeContext
{
    public static bool Contains(SemanticModel model, SyntaxNode node, CancellationToken cancellationToken)
    {
        var start = model.GetOperation(node, cancellationToken);
        for (var operation = start; operation is not null; operation = operation.Parent)
        {
            if (operation is IAnonymousFunctionOperation { Parent: IConversionOperation conversion }
                && IsExpression(conversion.Type))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsExpression(ITypeSymbol? type) =>
        type is
        {
            Name: "Expression",
            ContainingNamespace:
            {
                Name: "Expressions",
                ContainingNamespace:
                {
                    Name: "Linq",
                    ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true },
                },
            },
        };
}
