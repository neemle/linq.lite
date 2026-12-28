using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// An interceptor cannot name the element of a generic List<T>: a first link reading a wider one reads its sequence.
internal static class SequenceRoot
{
    private static readonly CollectionRoot Sequence = new(
        "global::System.Collections.Generic.IEnumerable<" + CollectionRoot.ElementMark + ">",
        string.Empty,
        CollectionWalk.Interface,
        string.Empty,
        true,
        false);

    public static PlanRoot Of(SemanticModel model, ChainWalk walk, PlanRoot root, CancellationToken cancellationToken)
    {
        if (walk.Links.Length < 2
            || root is not { Kind: RootKind.List, Collection: null }
            || TypeParameterReader.Read([root.Element]).IsEmpty)
        {
            return root;
        }

        var first = model.GetSymbolInfo(walk.Links[0], cancellationToken).Symbol as IMethodSymbol;
        if (LinqCall.Bind(first) is not { Operator: not null, Argument: ArgumentKind.Delegate } call
            || !WiderArray.Widens(model.Compilation, root.Element, call.Method.TypeArguments[0]))
        {
            return root;
        }

        var element = call.Method.TypeArguments[0];
        return new PlanRoot(RootKind.Collection, element, Sequence, [element], []) { ThroughSequence = true };
    }
}
