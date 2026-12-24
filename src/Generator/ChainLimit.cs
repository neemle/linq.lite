using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// Behind a Select a generic site names every element type once: only that many of them make its text grow squared.
public static class ChainLimit
{
    public const int CallsBeforeTheLast = Emitter.ShortChain;

    internal static bool IsExceededBy(SemanticModel model, ChainWalk walk, CancellationToken cancellationToken) =>
        walk.Links.Length - 1 > CallsBeforeTheLast
        && walk.Links.Any(link => LinkName.Of(link) == nameof(OperatorKind.Select))
        && IsGenericOverManyTypes(model, walk, cancellationToken);

    // A type the generated file cannot write makes its site generic too, and each of them keeps a parameter of its own.
    private static bool IsGenericOverManyTypes(
        SemanticModel model,
        ChainWalk walk,
        CancellationToken cancellationToken)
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
        var parameters = types.Parameters();
        return parameters.Any(parameter => parameter.Carried)
            || (!parameters.IsEmpty
                && named.Distinct<ITypeSymbol>(SymbolEqualityComparer.Default).Count() > CallsBeforeTheLast);
    }
}
