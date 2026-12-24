using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// string[] read as a sequence of object is an object[] to System.Linq: the run-time test of its array path holds.
internal static class WiderArray
{
    public static PlanRoot Read(Compilation compilation, PlanRoot root, ITypeSymbol? read) =>
        root is { Kind: RootKind.Array, Collection: null } && read is not null
        && Widens(compilation, root.Element, read)
            ? root with { Element = read }
            : root;

    public static bool Widens(Compilation compilation, ITypeSymbol element, ITypeSymbol read) =>
        compilation.ClassifyCommonConversion(element, read)
            is { IsImplicit: true, IsReference: true, IsIdentity: false };
}
