using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// Cast<T>() or OfType<T>() of a multi-dimensional array, or OfType<T>() of an array of references: none can throw.
internal static class OpenedRoot
{
    private const string Cast = "Cast";

    public static PlanRoot? Of(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        if (ReportSyntax.Unparenthesized(expression) is not InvocationExpressionSyntax call
            || Opening(model, call, cancellationToken) is not { } method
            || Grid(model, call, cancellationToken) is not { } grid
            || Filters(method, grid.ElementType, (CSharpCompilation)model.Compilation) is not { } filters
            || (grid.IsSZArray && !filters)
            || LinkLocation.Of(model, call, cancellationToken) is not { } location)
        {
            return null;
        }

        var element = method.TypeArguments[0];
        var root = new CollectionRoot(
            TypeFormat.Text(grid.WithNullableAnnotation(NullableAnnotation.None)),
            string.Empty,
            CollectionWalk.Grid,
            "Length",
            true,
            false);
        var opening = new SourceCall(
            method.Name, location, TypeFormat.Text(grid.ElementType), filters, Shared(grid.ElementType))
        {
            Vector = grid.IsSZArray,
        };
        ITypeSymbol[] written = [element, grid.ElementType];
        return new PlanRoot(RootKind.Collection, element, root, written, written, opening);
    }

    private static bool Shared(ITypeSymbol cell) => cell.TypeKind switch
    {
        TypeKind.Enum => true,
        TypeKind.TypeParameter => !cell.IsReferenceType,
        _ => cell.SpecialType is (>= SpecialType.System_SByte and <= SpecialType.System_UInt64)
            or SpecialType.System_IntPtr or SpecialType.System_UIntPtr,
    };

    private static IMethodSymbol? Opening(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol { ReducedFrom: not null } method
        && method is { Name: Cast or "OfType", TypeArguments.Length: 1 }
        && LinqCall.IsEnumerable(method.ContainingType)
            ? method
            : null;

    private static IArrayTypeSymbol? Grid(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        call.Expression is MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } member
        && model.GetTypeInfo(member.Expression, cancellationToken).Type is IArrayTypeSymbol grid
            ? grid
            : null;

    private static bool? Filters(IMethodSymbol method, ITypeSymbol cell, CSharpCompilation compilation)
    {
        var element = method.TypeArguments[0];
        var conversion = compilation.ClassifyConversion(cell, element);
        var kept = IsKept(conversion);
        if (method.Name == Cast || cell.IsValueType)
        {
            return kept && (method.Name == Cast || !IsNullable(cell)) ? false : null;
        }

        return IsTested(conversion) && cell.IsReferenceType && !IsNullable(element) ? true : null;
    }

    private static bool IsTested(Conversion conversion) =>
        IsKept(conversion) || conversion.IsReference || conversion.IsUnboxing;

    private static bool IsKept(Conversion conversion) =>
        conversion.IsIdentity || (conversion.IsImplicit && (conversion.IsReference || conversion.IsBoxing));

    private static bool IsNullable(ITypeSymbol type) =>
        type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
        || type is { IsReferenceType: true, NullableAnnotation: NullableAnnotation.Annotated };
}
