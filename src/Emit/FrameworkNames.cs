using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The names a consumer must leave free for generated code to bind what it means.
public static class FrameworkNames
{
    private const string Suffix = "Attribute";

    // Framework types that generated code names: a consumer's type of the same full name would take their place.
    // With them, Exception, ExtensionAttribute and Type: the compiler looks them up for that code and reports a
    // library's second one.
    public static IReadOnlyList<string> All { get; } =
    [
        "System.AppContext", "System.ArgumentNullException", "System.ArgumentOutOfRangeException", "System.Array",
        "System.Attribute", "System.AttributeTargets", "System.AttributeUsageAttribute", "System.Buffers.ArrayPool`1",
        "System.Collections.Generic.EqualityComparer`1", "System.Collections.Generic.IEnumerable`1",
        "System.Collections.Generic.IEnumerator`1", "System.Collections.Generic.IList`1",
        "System.Collections.Generic.List`1", "System.Collections.IEnumerable", "System.Collections.IEnumerator",
        "System.Diagnostics.CodeAnalysis.FeatureSwitchDefinitionAttribute",
        "System.Environment", "System.Exception", "System.Func`2", "System.Func`3", "System.GC",
        "System.InvalidOperationException", "System.Linq.Enumerable", "System.Math", "System.MemoryExtensions",
        "System.NotSupportedException", "System.ReadOnlySpan`1",
        "System.Runtime.CompilerServices.ExtensionAttribute", "System.Runtime.CompilerServices.InlineArrayAttribute",
        "System.Runtime.CompilerServices.MethodImplAttribute", "System.Runtime.CompilerServices.MethodImplOptions",
        "System.Runtime.CompilerServices.RuntimeFeature", "System.Runtime.CompilerServices.Unsafe",
        "System.Runtime.InteropServices.CollectionsMarshal", "System.Runtime.InteropServices.LayoutKind",
        "System.Runtime.InteropServices.RuntimeInformation", "System.Runtime.InteropServices.StructLayoutAttribute",
        "System.Span`1", "System.Threading.Interlocked", "System.Threading.Volatile", "System.Type",
        "System.ValueTuple`1", "System.ValueTuple`2", "System.ValueTuple`3", "System.ValueTuple`4",
        "System.ValueTuple`5", "System.ValueTuple`6", "System.ValueTuple`7", "System.ValueTuple`8",
    ];

    // Framework types that the compiler alone looks up by name to compile generated code. It prefers a consumer's
    // own source type to the framework's; a library's type does not replace the framework's.
    public static IReadOnlyList<string> Compiled { get; } =
    [
        // An inline array is read as a span through it.
        "System.Runtime.InteropServices.MemoryMarshal",

        // Marks the compiler puts on ref structs and annotated signatures.
        "System.Runtime.CompilerServices.IsByRefLikeAttribute", "System.Runtime.CompilerServices.NullableAttribute",
        "System.Runtime.CompilerServices.NullableContextAttribute",
    ];

    // The names generated code writes without a namespace, so that every import of its namespace is searched.
    // The location attribute is not one of them: it is written through an alias, which no other type competes with.
    public static IReadOnlyList<string> Unqualified { get; } =
    [
        "ArgumentNullException", "ArgumentOutOfRangeException", "EqualityComparer`1", "IEnumerable", "IEnumerable`1",
        "IEnumerator", "IEnumerator`1", "InvalidOperationException", "NotSupportedException", "var",
    ];

    // Full names that the framework leaves free, where a consumer's type would be found beside the one meant: an
    // unqualified name in any import, and an attribute name with the suffix that the compiler adds by itself.
    public static IReadOnlyList<string> Rivals { get; } =
    [
        .. Emitter.Imports.SelectMany(space => Unqualified.Select(name => space + "." + name)).Except(All),
        .. All.Where(name => name.EndsWith(Suffix, StringComparison.Ordinal)
                && !name.EndsWith("." + Suffix, StringComparison.Ordinal))
            .Select(name => name + Suffix),
    ];
}
