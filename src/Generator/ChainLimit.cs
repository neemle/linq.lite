using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// Behind a Select each carrier of a generic site names all type parameters before it: that text grows with the square.
public static class ChainLimit
{
    public const int CallsBeforeTheLast = 65;

    internal static bool IsExceededBy(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken) =>
        walk.Links.Length - 1 > CallsBeforeTheLast
        && walk.Links.Any(link => LinkName.Of(link) == nameof(OperatorKind.Select))
        && IsGeneric(model, walk, cancellationToken);

    private static bool IsGeneric(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken) =>
        TypeParameterReader.Read(walk.Links
            .Select(link => model.GetSymbolInfo(link, cancellationToken).Symbol)
            .OfType<IMethodSymbol>()
            .SelectMany(method => method.TypeArguments)) is not { IsEmpty: true };
}
