using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// An anonymous key has no name: a join reads it as object, which calls the same members of the key (LINQ-552).
internal static class AnonymousKey
{
    // The other sequence, the two key selectors and the result selector; a comparer of anonymous keys stays behind.
    private const int Uncompared = 4;

    private const int Key = 2;

    public static LinqCall? Erased(Compilation compilation, LinqCall? call)
    {
        if (call?.Operator is not { } op
            || !OperatorTraits.Pairs(op)
            || call.Parameters.Length != Uncompared
            || call.Method.TypeArguments[Key] is not INamedTypeSymbol { IsAnonymousType: true })
        {
            return null;
        }

        var method = call.Method;
        var key = compilation.GetSpecialType(SpecialType.System_Object);
        var erased = method.ConstructedFrom.Construct(
            method.TypeArguments.SetItem(Key, key), method.TypeArgumentNullableAnnotations);
        return call with { Method = erased };
    }
}
