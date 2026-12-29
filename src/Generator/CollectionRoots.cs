using System;
using System.Collections.Generic;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// The framework collections walked by their own enumerator; every other class or struct is walked as IEnumerable<T>.
internal static class CollectionRoots
{
    private const string Text = "System.String";

    private static readonly Dictionary<string, CollectionWalk> Views = new(StringComparer.Ordinal)
    {
        { "System.Collections.Immutable.ImmutableArray`1", CollectionWalk.Immutable },
        { "System.ArraySegment`1", CollectionWalk.Segment },
    };

    private static readonly HashSet<string> Disposed = new(StringComparer.Ordinal)
    {
        "System.Collections.Immutable.ImmutableHashSet`1", "System.Collections.Immutable.ImmutableList`1",
    };

    private static readonly Dictionary<string, (string Size, bool HoldsCount)> Walked = new(StringComparer.Ordinal)
    {
        { "System.Collections.Generic.HashSet`1", ("Count", true) },
        { "System.Collections.Generic.Queue`1", ("Count", false) },
        { "System.Collections.Generic.Stack`1", ("Count", false) },
        { "System.Collections.Generic.SortedSet`1", ("Count", true) },
        { "System.Collections.Generic.LinkedList`1", ("Count", true) },
        { "System.Collections.Generic.Dictionary`2", ("Count", true) },
        { "System.Collections.Generic.Dictionary`2+KeyCollection", ("Count", true) },
        { "System.Collections.Generic.Dictionary`2+ValueCollection", ("Count", true) },
    };

    public static PlanRoot? Of(INamedTypeSymbol type, bool held, ITypeSymbol? bound, Compilation compilation)
    {
        var definition = type.OriginalDefinition;
        var name = MetadataName(definition);
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct) || Element(type, bound) is not { } element)
        {
            return null;
        }

        return Row(name) is { } row && IsFramework(definition, name, compilation)
            ? Framework(type, element, held, row, compilation)
            : Foreign(type, element, held);
    }

    private static RootKind Kind(INamedTypeSymbol type, ITypeSymbol element) =>
        Implements(type, SpecialType.System_Collections_Generic_IList_T, element)
            ? RootKind.Listed
            : RootKind.Collection;

    private static PlanRoot Foreign(INamedTypeSymbol type, ITypeSymbol element, bool held)
    {
        var kind = Kind(type, element);
        var closed = kind == RootKind.Listed || type.IsSealed || type.IsValueType || held;
        return new PlanRoot(kind, element, Enumerated(type, element, closed), [element], []);
    }

    private static PlanRoot Framework(
        INamedTypeSymbol type,
        ITypeSymbol element,
        bool held,
        (CollectionWalk Walk, string Size, bool HoldsCount) row,
        Compilation compilation)
    {
        var owner = type.TypeArguments.Length > 0 ? type : type.ContainingType ?? type;
        var parameter = Element(type.OriginalDefinition, null) as ITypeParameterSymbol;
        var open = parameter is null ? null : Unannotated(owner.TypeArguments[parameter.Ordinal]);
        var root = new CollectionRoot(
            Written(owner, parameter, open),
            SymbolEqualityComparer.Default.Equals(owner, type) ? string.Empty : type.Name,
            row.Walk,
            row.Size,
            held || type.IsSealed || type.IsValueType,
            row.HoldsCount);
        var others = owner.TypeArguments
            .Where((argument, index) => index != parameter?.Ordinal && !IsOver(argument, open, compilation))
            .ToList();
        return new PlanRoot(Kind(type, element), element, root, [type, .. owner.TypeArguments], others);
    }

    private static CollectionRoot Enumerated(INamedTypeSymbol type, ITypeSymbol element, bool closed) => new(
        "global::System.Collections.Generic.IEnumerable<" + CollectionRoot.ElementMark + ">",
        string.Empty,
        CollectionWalk.Interface,
        string.Empty,
        closed,
        Implements(type, SpecialType.System_Collections_Generic_ICollection_T, element));

    private static bool Implements(INamedTypeSymbol type, SpecialType kind, ITypeSymbol element) =>
        type.AllInterfaces.Any(implemented => implemented.OriginalDefinition.SpecialType == kind
            && SymbolEqualityComparer.Default.Equals(implemented.TypeArguments[0], element));

    private static (CollectionWalk Walk, string Size, bool HoldsCount)? Row(string name) =>
        name == Text ? (CollectionWalk.Index, "Length", false)
        : Views.TryGetValue(name, out var view) ? (view, "Count", true)
        : Disposed.Contains(name) ? (CollectionWalk.Disposed, "IsEmpty", true)
        : Walked.TryGetValue(name, out var row) ? (CollectionWalk.Enumerator, row.Size, row.HoldsCount)
        : null;

    private static bool IsFramework(INamedTypeSymbol definition, string name, Compilation compilation) =>
        !definition.Locations.Any(location => location.IsInSource)
        && SymbolEqualityComparer.Default.Equals(definition, compilation.GetTypeByMetadataName(name));

    private static ITypeSymbol? Element(INamedTypeSymbol type, ITypeSymbol? bound)
    {
        var sequences = type.AllInterfaces
            .Where(implemented => implemented.OriginalDefinition.SpecialType
                == SpecialType.System_Collections_Generic_IEnumerable_T)
            .Take(2)
            .ToList();
        return sequences.Count == 1 ? sequences[0].TypeArguments[0]
            : sequences.Count == 2 ? bound
            : null;
    }

    private static ITypeParameterSymbol? Unannotated(ITypeSymbol argument) =>
        argument is ITypeParameterSymbol { NullableAnnotation: not NullableAnnotation.Annotated } parameter
            ? parameter
            : null;

    private static bool IsOver(ITypeSymbol argument, ITypeParameterSymbol? open, Compilation compilation) =>
        open is not null
        && TypeSupport.IsWritten(argument, compilation)
        && TypeParameterReader.Symbols([argument])
            .All(parameter => SymbolEqualityComparer.Default.Equals(parameter, open))
        && !ConstrainedUse.In(argument);

    private static string Written(
        INamedTypeSymbol owner,
        ITypeParameterSymbol? element,
        ITypeParameterSymbol? open)
    {
        var text = TypeFormat.Text(owner.OriginalDefinition);
        if (owner.TypeArguments.Length == 0)
        {
            return text;
        }

        var arguments = owner.TypeArguments.Select((argument, index) =>
            element?.Ordinal == index ? CollectionRoot.ElementMark
            : open is null ? TypeFormat.Text(argument)
            : TypeFormat.Marked(argument, open, CollectionRoot.ElementMark));
        return text.Substring(0, text.IndexOf('<')) + "<" + string.Join(", ", arguments) + ">";
    }

    private static string MetadataName(INamedTypeSymbol definition) => definition.ContainingType is { } outer
        ? MetadataName(outer) + "+" + definition.MetadataName
        : definition.ContainingNamespace.ToDisplayString() + "." + definition.MetadataName;
}
