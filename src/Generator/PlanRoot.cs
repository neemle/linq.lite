using System.Collections.Generic;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using EmitLocation = LinqLite.Emit.Location;

namespace LinqLite.Generator;

internal sealed record PlanRoot(
    RootKind Kind,
    ITypeSymbol Element,
    CollectionRoot? Collection = null,
    IReadOnlyList<ITypeSymbol>? Written = null,
    IReadOnlyList<ITypeSymbol>? Others = null,
    SourceCall? Opening = null,
    EmitLocation? Location = null)
{
    private const string ListMetadataName = "System.Collections.Generic.List`1";

    public bool ThroughSequence { get; init; }

    public bool Derived { get; init; }

    public static PlanRoot? Of(ITypeSymbol? type, Compilation compilation) => type switch
    {
        IArrayTypeSymbol { IsSZArray: true } array => new PlanRoot(RootKind.Array, array.ElementType),
        INamedTypeSymbol { TypeArguments.Length: 1 } named when IsList(named, compilation) =>
            new PlanRoot(RootKind.List, named.TypeArguments[0]),
        _ => null,
    };

    // A Range or Repeat call starts the chain itself; its location is null where it cannot be intercepted.
    public static PlanRoot? Generated(
        SemanticModel model,
        ExpressionSyntax expression,
        CancellationToken cancellationToken) =>
        ReportSyntax.Unparenthesized(expression) is InvocationExpressionSyntax call
        && Called(model.GetSymbolInfo(call, cancellationToken).Symbol as IMethodSymbol) is { } generated
            ? generated with { Location = LinkLocation.Of(model, call, cancellationToken) }
            : null;

    public static bool IsCall(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        Called(model.GetSymbolInfo(call, cancellationToken).Symbol as IMethodSymbol) is not null;

    private static PlanRoot? Called(IMethodSymbol? method) =>
        method is { IsStatic: true, ReducedFrom: null } && LinqCall.IsEnumerable(method.ContainingType)
            ? (method.Name, method.TypeArguments.Length, method.Parameters.Length) switch
            {
                (nameof(RootKind.Range), 0, 2) => new PlanRoot(RootKind.Range, method.Parameters[0].Type),
                (nameof(RootKind.Repeat), 1, 2) => new PlanRoot(RootKind.Repeat, method.TypeArguments[0]),
                _ => null,
            }
            : null;

    public static PlanRoot? At(
        SemanticModel model,
        ExpressionSyntax expression,
        ITypeSymbol? type,
        LinqCall? first,
        CancellationToken cancellationToken)
    {
        var compilation = model.Compilation;
        if (Of(type, compilation) is { } plain)
        {
            return plain;
        }

        if (type is not INamedTypeSymbol named)
        {
            return null;
        }

        if (named.TypeKind == TypeKind.Interface)
        {
            return DeclaredRoots.Of(named, first);
        }

        var bound = first?.Method.TypeArguments.FirstOrDefault();
        if (ListOf(named, compilation) is { } list && !IsOtherSequence(named, list.TypeArguments[0], bound))
        {
            var own = (named.IsSealed || ExactRoot.Is(model, expression, cancellationToken))
                && DerivedList.EnumeratesAsAList(named, list);
            return DerivedList.Of(list.TypeArguments[0], first, own);
        }

        var held = ExactRoot.Is(model, expression, cancellationToken);
        return CollectionRoots.Of(named, held, bound, compilation)?.Through(first);
    }

    private static bool IsOtherSequence(INamedTypeSymbol type, ITypeSymbol listed, ITypeSymbol? bound) =>
        bound is not null
        && !SymbolEqualityComparer.Default.Equals(bound, listed)
        && type.AllInterfaces.Count(implemented => implemented.OriginalDefinition.SpecialType
            == SpecialType.System_Collections_Generic_IEnumerable_T) > 1;

    private static INamedTypeSymbol? ListOf(INamedTypeSymbol type, Compilation compilation)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (IsList(current, compilation))
            {
                return current;
            }
        }

        return null;
    }

    private PlanRoot Through(LinqCall? first) =>
        Collection is { Walk: CollectionWalk.Immutable } && first is not null
        && LinqCall.IsImmutable(first.Method.ContainingType)
            ? this with { Kind = RootKind.Array }
            : this;

    public bool FitsGenericSites(PlanTypes types) => Collection is null
        || (types.AreNamed(Others!)
            && (Collection.NamesElement || Collection.Walk == CollectionWalk.Index || types.Parameters().IsEmpty));

    private static bool IsList(INamedTypeSymbol type, Compilation compilation) =>
        SymbolEqualityComparer.Default.Equals(type.OriginalDefinition,
            compilation.GetTypeByMetadataName(ListMetadataName));
}
