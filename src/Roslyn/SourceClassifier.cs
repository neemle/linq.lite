// Ported from dotnet/runtime v10.0.0, System.Linq Skip.cs, Take.cs, SkipTake.SpeedOpt.cs (IListSkipTakeIterator), Select.SpeedOpt.cs, OfType.cs and Cast.cs (which static types take the IList<T> path and which source an OfType or a Cast reads through the non-generic
// enumerator); MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
using Microsoft.CodeAnalysis;

namespace Neemle.LinqLite.Roslyn;

/// <summary>
/// The source taxonomy of the planner (docs/design-stage-composition.md, 3.4): what the static type of a source tells about the BCL class that will run it (a List&lt;T&gt; or a class derived from it, a sealed class of the project that
/// implements IList&lt;T&gt; or ICollection&lt;T&gt;, a class that implements IList&lt;T&gt;, a non-generic collection) and the Cast and OfType gate that reads it. Moved from the planner's ListPartition and CastDispatch files; the BCL behaviour each
/// answer stands for is quoted next to it.
/// </summary>
public static class SourceClassifier
{
    // OfType<T> to a reference type over a source whose static type is a non-generic collection (IEnumerable, ArrayList, ...), as the first stage. OfType.cs (v10.0.0): `default(TResult) is not null && source is IEnumerable<TResult>`
    // is the only shortcut, and it is for value types, so a reference-type OfType is always OfTypeIterator: it takes the non-generic enumerator with IEnumerable.GetEnumerator, skips what is not a TResult and
    // disposes the enumerator when it is IDisposable (what foreach over IEnumerable does).
    public static bool NonGenericOfType(IMethodSymbol method, int argumentCount, ITypeSymbol output, ITypeSymbol sourceType) =>
        method.Name == "OfType" && argumentCount == 0 && output is { IsReferenceType: true, TypeKind: not TypeKind.TypeParameter }
        && sourceType is { IsReferenceType: true, TypeKind: not (TypeKind.Array or TypeKind.TypeParameter) }
        && (sourceType.ToDisplayString() == "System.Collections.IEnumerable" || sourceType.AllInterfaces.Any(t => t.ToDisplayString() == "System.Collections.IEnumerable"));

    // A sealed class of the project that implements IList<T> and is no List<T>: no BCL iterator can be that object and it cannot be a subclass, so the BCL takes the IList<T> partition path (SpeedOptimizedSkipIterator,
    // SpeedOptimizedTakeIterator), and it reads the source through the interface members exactly as it does a List<T>.
    public static bool IsUserSealedIList(ITypeSymbol? type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class, IsSealed: true } named && named.Locations.Any(l => l.IsInSource) && !IsListType(named)
        && named.AllInterfaces.Any(i => i.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IList<T>");
    // A sealed class of the project that implements ICollection<T> (and maybe IList<T>) and is no List<T>: its run-time type is that class, so no BCL iterator can be the object and the BCL reads it through ICollection<T> (Count, CopyTo, Contains)
    // and, when it is an IList<T>, through the indexer. Terminals that only need the collection interface are ported for it; the ones that need the list are, only if it is one.
    public static bool IsUserSealedCollection(ITypeSymbol? type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class, IsSealed: true } named && named.Locations.Any(l => l.IsInSource) && !IsListType(named)
        && named.AllInterfaces.Any(i => i.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.ICollection<T>");
    public static bool IsUserSealedListCollection(ITypeSymbol? type) => IsUserSealedCollection(type) && type!.AllInterfaces.Any(i => i.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IList<T>");
    public static bool IsListLike(ITypeSymbol? type) => IsListType(type) || IsUserSealedIList(type);

    // The static type is List<T> or a class derived from it: the BCL takes the IList<T> path for every such object. (For an IList<T> or IEnumerable<T> typed source the run-time object may be a private System.Linq
    // iterator whose own Skip and Take overrides merge their window with the new one, which generated code cannot reproduce without knowing it.)
    public static bool IsListType(ITypeSymbol? type)
    {
        for (var current = type as INamedTypeSymbol; current != null; current = current.BaseType)
            if (current.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>") return true;
        return false;
    }

    // A class (not an interface, not a struct) that implements IList<T> and is no List<T>: the BCL takes the same IList<T> path for it, and every read goes through the interface, as in the generated partition. The object cannot be one of the private
    // System.Linq iterators that are IList<T> themselves, because those are not nameable types.
    public static bool IsIListClass(ITypeSymbol? type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class, IsAnonymousType: false } named && !IsListType(type) && named.AllInterfaces.Any(i => i.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IList<T>");
    public static bool IsPartitionList(ITypeSymbol? type) => IsListType(type) || IsIListClass(type);

    public static bool IsNonGenericCollection(ITypeSymbol? type) =>
        type is { IsReferenceType: true, TypeKind: not (TypeKind.Array or TypeKind.TypeParameter or TypeKind.Dynamic) }
        && (type.ToDisplayString() == "System.Collections.IEnumerable" || type.AllInterfaces.Any(t => t.ToDisplayString() == "System.Collections.IEnumerable"))
        && !type.AllInterfaces.Any(t => t.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IEnumerable<T>")
        && type.OriginalDefinition.ToDisplayString() != "System.Collections.Generic.IEnumerable<T>";
}
