using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using EmitLocation = LinqLite.Emit.Location;

namespace LinqLite.Generator;

internal sealed record PlanRoot(RootKind Kind, ITypeSymbol Element, EmitLocation? Location = null)
{
    private const string ListMetadataName = "System.Collections.Generic.List`1";

    public static PlanRoot? At(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        var root = ReportSyntax.Unparenthesized(expression);
        return root is InvocationExpressionSyntax call
            && Called(model.GetSymbolInfo(call, cancellationToken).Symbol as IMethodSymbol) is { } generated
                ? generated with { Location = LinkLocation.Of(model, call, cancellationToken) }
                : Of(model.GetTypeInfo(root, cancellationToken).Type, model.Compilation)
                    ?? ProvenSource.Of(model, root, cancellationToken);
    }

    public static bool IsCall(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        Called(model.GetSymbolInfo(call, cancellationToken).Symbol as IMethodSymbol) is not null;

    public static PlanRoot? Of(ITypeSymbol? type, Compilation compilation) => type switch
    {
        IArrayTypeSymbol { IsSZArray: true } array => new PlanRoot(RootKind.Array, array.ElementType),
        INamedTypeSymbol { TypeArguments.Length: 1 } named when IsList(named, compilation) =>
            new PlanRoot(RootKind.List, named.TypeArguments[0]),
        _ => null,
    };

    private static PlanRoot? Called(IMethodSymbol? method) =>
        method is { IsStatic: true, ReducedFrom: null } && LinqCall.IsEnumerable(method.ContainingType)
            ? (method.Name, method.TypeArguments.Length, method.Parameters.Length) switch
            {
                (nameof(RootKind.Range), 0, 2) => new PlanRoot(RootKind.Range, method.Parameters[0].Type),
                (nameof(RootKind.Repeat), 1, 2) => new PlanRoot(RootKind.Repeat, method.TypeArguments[0]),
                _ => null,
            }
            : null;

    private static bool IsList(INamedTypeSymbol type, Compilation compilation) =>
        SymbolEqualityComparer.Default.Equals(type.OriginalDefinition,
            compilation.GetTypeByMetadataName(ListMetadataName));
}
