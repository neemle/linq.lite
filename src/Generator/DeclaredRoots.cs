using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// A framework collection interface as the static type: the object is unknown, so only what System.Linq asks of any.
internal static class DeclaredRoots
{
    public static PlanRoot? Of(INamedTypeSymbol type, LinqCall? first)
    {
        var (name, listed, holds) = type.OriginalDefinition.SpecialType switch
        {
            SpecialType.System_Collections_Generic_IList_T => ("IList", true, true),
            SpecialType.System_Collections_Generic_ICollection_T => ("ICollection", false, true),
            SpecialType.System_Collections_Generic_IReadOnlyList_T => ("IReadOnlyList", false, false),
            SpecialType.System_Collections_Generic_IReadOnlyCollection_T => ("IReadOnlyCollection", false, false),
            _ => (string.Empty, false, false),
        };
        if (name.Length == 0 || !Accepts(first, listed, holds))
        {
            return null;
        }

        var element = type.TypeArguments[0];
        var owner = "global::System.Collections.Generic." + name + "<" + CollectionRoot.ElementMark + ">";
        var root = new CollectionRoot(owner, string.Empty, CollectionWalk.Interface, "Count", false, holds)
        {
            IsOpen = true,
        };
        return new PlanRoot(listed ? RootKind.Listed : RootKind.Collection, element, root, [element], []);
    }

    private static bool Accepts(LinqCall? first, bool listed, bool holds) =>
        Wraps(first) || Maps(first) || (holds && Asks(first, listed));

    private static bool Wraps(LinqCall? first) =>
        first?.Operator is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    // Select sorts the object by its run-time type, so the generated code does the same (RunTimeRoot).
    private static bool Maps(LinqCall? first) => first?.Operator is OperatorKind.Select;

    private static bool Asks(LinqCall? first, bool listed) => first is { Operator: null } && first.Terminal switch
    {
        TerminalKind.Count or TerminalKind.Any or TerminalKind.Contains => true,
        TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault => listed,
        TerminalKind.Single or TerminalKind.SingleOrDefault => listed,
        _ => false,
    };
}
