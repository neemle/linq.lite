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

    // A type the generated file cannot write makes its site generic too.
    private static bool IsGeneric(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken)
    {
        var named = walk.Links
            .Select(link => model.GetSymbolInfo(link, cancellationToken).Symbol)
            .OfType<IMethodSymbol>()
            .SelectMany(method => method.TypeArguments)
            .ToList();
        if (named.Count == 0)
        {
            return false;
        }

        var types = new PlanTypes(model.Compilation, named[0]);
        types.AddRange(named);
        return !types.Parameters().IsEmpty;
    }
}
