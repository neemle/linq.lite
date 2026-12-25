using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// Cast or OfType behind a link. A Cast to the element it is given, and OfType over or to a value type, are no links.
internal sealed record ConvertingLink(OperatorKind Operator, ITypeSymbol Consumed, ITypeSymbol Result, bool Upcast)
{
    private const string Cast = nameof(OperatorKind.Cast);

    private const string OfType = nameof(OperatorKind.OfType);

    public static ConvertingLink? Of(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        LinkName.Of(call) is Cast or OfType
        && model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol { TypeArguments.Length: 1 } method
        && LinqCall.IsEnumerable(method.ContainingType)
        && Made(model, call, cancellationToken) is { } made
            ? Read((CSharpCompilation)model.Compilation, method.Name == Cast, made, method.TypeArguments[0])
            : null;

    private static ITypeSymbol? Made(
        SemanticModel model,
        InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        LinkSource.Of(model, call, cancellationToken) is { } source
        && ChainWalk.Through(model, source, cancellationToken) is InvocationExpressionSyntax below
        && ChainWalk.IsOperatorCall(model, below, cancellationToken)
        && model.GetTypeInfo(below, cancellationToken).Type is INamedTypeSymbol
        {
            OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T
        } sequence
            ? sequence.TypeArguments[0]
            : null;

    private static ConvertingLink? Read(CSharpCompilation compilation, bool cast, ITypeSymbol made, ITypeSymbol read)
    {
        if (made.TypeKind == TypeKind.Dynamic || read.TypeKind == TypeKind.Dynamic)
        {
            return null;
        }

        if (!cast)
        {
            return IsTested(made, read) ? new ConvertingLink(OperatorKind.OfType, made, read, false) : null;
        }

        var conversion = compilation.ClassifyConversion(made, read);
        return ElementSpelling.IsSame(compilation, made, read)
            ? null
            : new ConvertingLink(OperatorKind.Cast, made, read, conversion is { IsImplicit: true, IsReference: true });
    }

    private static bool IsTested(ITypeSymbol made, ITypeSymbol read) =>
        made.IsReferenceType
        && read is { IsReferenceType: true, NullableAnnotation: not NullableAnnotation.Annotated }
        && OpenedRoot.IsWritableInATest(read);
}
