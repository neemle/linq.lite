using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The names a consumer must leave free for generated code to bind what it means.
public static class FrameworkNames
{
    public const string NativeInteger = "nint";

    public const string KeywordedType = "System.IntPtr";

    private const string Suffix = "Attribute";

    public static IReadOnlyList<string> All { get; } =
    [
        "System.AppContext", "System.ArgumentNullException", "System.ArgumentOutOfRangeException", "System.Array",
        "System.ArraySegment`1",
        "System.Attribute", "System.AttributeTargets", "System.AttributeUsageAttribute", "System.BitConverter",
        "System.Buffers.ArrayPool`1",
        "System.Collections.Generic.Comparer`1", "System.Comparison`1",
        "System.Collections.Generic.EqualityComparer`1", "System.Collections.Generic.ICollection`1",
        "System.Collections.Generic.IComparer`1", "System.Collections.Generic.IEqualityComparer`1",
        "System.Collections.Generic.IEnumerable`1", "System.Collections.Generic.IEnumerator`1",
        "System.Collections.Generic.IList`1", "System.Collections.Generic.IReadOnlyCollection`1",
        "System.Collections.Generic.IReadOnlyList`1", "System.Collections.Generic.List`1",
        "System.Collections.ICollection",
        "System.Collections.IEnumerable",
        "System.Collections.IEnumerator", "System.Collections.Generic.Dictionary`2",
        "System.Collections.Generic.HashSet`1", "System.Collections.Generic.Queue`1",
        "System.Diagnostics.CodeAnalysis.FeatureSwitchDefinitionAttribute",
        "System.Environment", "System.Exception", "System.Func`2", "System.Func`3", "System.GC", "System.IDisposable",
        "System.Index", "System.Int128", "System.Int32", "System.IntPtr", "System.InvalidOperationException",
        "System.Linq.Enumerable", "System.Linq.IGrouping`2", "System.Linq.ILookup`2",
        "System.Linq.IOrderedEnumerable`1", "System.Math",
        "System.MemoryExtensions",
        "System.NotSupportedException", "System.Nullable`1", "System.OutOfMemoryException",
        "System.Numerics.Vector", "System.Numerics.Vector`1", "System.Range",
        "System.ReadOnlySpan`1", "System.Reflection.DefaultMemberAttribute",
        "System.Runtime.CompilerServices.ExtensionAttribute", "System.Runtime.CompilerServices.InlineArrayAttribute",
        "System.Runtime.CompilerServices.IsReadOnlyAttribute",
        "System.Runtime.CompilerServices.MethodImplAttribute", "System.Runtime.CompilerServices.MethodImplOptions",
        "System.Runtime.CompilerServices.RuntimeFeature", "System.Runtime.CompilerServices.RuntimeHelpers",
        "System.Runtime.CompilerServices.Unsafe",
        "System.Runtime.InteropServices.CollectionsMarshal", "System.Runtime.InteropServices.GCHandle`1",
        "System.Runtime.InteropServices.ImmutableCollectionsMarshal", "System.Runtime.InteropServices.LayoutKind",
        "System.Runtime.InteropServices.MemoryMarshal",
        "System.Runtime.InteropServices.RuntimeInformation", "System.Runtime.InteropServices.StructLayoutAttribute",
        "System.Span`1", "System.StringComparer", "System.ThreadStaticAttribute",
        "System.Threading.Interlocked", "System.Threading.Volatile", "System.Type", "System.TypeCode",
        "System.UInt128", "System.UIntPtr",
        "System.ValueTuple`1", "System.ValueTuple`2", "System.ValueTuple`3", "System.ValueTuple`4",
        "System.ValueTuple`5", "System.ValueTuple`6", "System.ValueTuple`7", "System.ValueTuple`8",
    ];

    public static IReadOnlyList<string> Compiled { get; } =
    [
        "System.Runtime.CompilerServices.IsByRefLikeAttribute", "System.Runtime.CompilerServices.NullableAttribute",
        "System.Runtime.CompilerServices.NullableContextAttribute",
        "System.Runtime.CompilerServices.TupleElementNamesAttribute",
    ];

    public static IReadOnlyList<string> Warned { get; } =
    [
        "System.MarshalByRefObject", "System.Runtime.CompilerServices.CompilerGeneratedAttribute",
        "System.Runtime.CompilerServices.RuntimeHelpers", "System.Security.Permissions.SecurityAttribute",
        "System.Threading.Tasks.Task", "System.Threading.Tasks.Task`1",
    ];

    public static IReadOnlyList<string> Unqualified { get; } =
    [
        "ArgumentNullException", "ArgumentOutOfRangeException", "EqualityComparer`1", "IEnumerable", "IEnumerable`1",
        "IEnumerator", "IEnumerator`1", "InvalidOperationException", "NotSupportedException", "var", NativeInteger,
    ];

    public static IReadOnlyList<string> Rivals { get; } =
    [
        .. Emitter.Imports.SelectMany(space => Unqualified.Select(name => space + "." + name)).Except(All),
        .. All.Where(name => name.EndsWith(Suffix, StringComparison.Ordinal)
                && !name.EndsWith("." + Suffix, StringComparison.Ordinal))
            .Select(name => name + Suffix),
    ];
}
