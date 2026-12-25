using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// Cast<T>() or OfType<T>() of a multi-dimensional array, read as boxed cells convert; OfType<T>() of a reference array.
internal static class OpenedRoot
{
    private const string Cast = "Cast";

    public static PlanRoot? Of(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken)
    {
        if (ReportSyntax.Unparenthesized(expression) is not InvocationExpressionSyntax call
            || Opening(model, call, cancellationToken) is not { } method
            || Grid(model, call, cancellationToken) is not { } grid
            || IsPointer(grid.ElementType)
            || Read(method, grid.ElementType, (CSharpCompilation)model.Compilation) is not { } read
            || IsLeftAsArray(grid, method.TypeArguments[0], read.Filters)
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
        var cell = TypeFormat.Text(grid.ElementType);
        var opening = new SourceCall(
            method.Name,
            location,
            cell,
            read.Filters,
            Shared(grid.ElementType),
            read.Converts)
        {
            Vector = grid.IsSZArray,
        };
        ITypeSymbol[] written = [element, grid.ElementType];
        return new PlanRoot(RootKind.Collection, element, root, written, written, opening);
    }

    // The cells are read through generic type arguments, which a pointer cannot be.
    private static bool IsPointer(ITypeSymbol cell) => cell.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer;

    private static bool IsLeftAsArray(IArrayTypeSymbol grid, ITypeSymbol element, bool filters) =>
        grid.IsSZArray && !(filters && grid.ElementType.IsReferenceType && !IsNullable(element));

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

    private static (bool Filters, bool Converts)? Read(
        IMethodSymbol method,
        ITypeSymbol cell,
        CSharpCompilation compilation)
    {
        var element = method.TypeArguments[0];
        var conversion = compilation.ClassifyConversion(cell, element);
        var kept = IsKept(conversion);
        if (method.Name == Cast)
        {
            return (false, !kept);
        }

        if (cell.IsValueType)
        {
            return IsWrapped(element, cell) ? (false, false)
                : kept || IsWrapped(cell, element) ? (IsNullable(cell), false)
                : null;
        }

        return cell.IsReferenceType && IsTested(conversion, kept, element) ? (true, false) : null;
    }

    private static bool IsTested(Conversion conversion, bool kept, ITypeSymbol element) =>
        (kept || conversion.IsReference || conversion.IsUnboxing) && IsWritableInATest(element);

    private static bool IsWritableInATest(ITypeSymbol type) =>
        type is not IArrayTypeSymbol { ElementType: var inner }
        || (IsPlainlyNamed(inner) && IsWritableInATest(inner));

    private static bool IsPlainlyNamed(ITypeSymbol inner) =>
        inner.IsValueType || inner.NullableAnnotation != NullableAnnotation.Annotated;

    private static bool IsWrapped(ITypeSymbol nullable, ITypeSymbol value) =>
        nullable is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } named
        && SymbolEqualityComparer.Default.Equals(named.TypeArguments[0], value);

    private static bool IsKept(Conversion conversion) =>
        conversion.IsIdentity || (conversion.IsImplicit && (conversion.IsReference || conversion.IsBoxing));

    private static bool IsNullable(ITypeSymbol type) =>
        type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
        || type is { IsReferenceType: true, NullableAnnotation: NullableAnnotation.Annotated };
}
