using System.Collections.Generic;

namespace LinqLite.Emit;

// The framework types that generated code names. A consumer's type of the same full name takes their place in the
// consumer's compilation, so the front end intercepts nothing beside one; a test derives the names from emitted code.
// Unsafe is written by the interface call of a generic fold, which no plan of a table shape reaches.
public static class FrameworkNames
{
    public static IReadOnlyList<string> All { get; } =
    [
        "System.AppContext", "System.ArgumentNullException", "System.ArgumentOutOfRangeException", "System.Array",
        "System.Attribute", "System.AttributeTargets", "System.AttributeUsageAttribute", "System.Buffers.ArrayPool`1",
        "System.Collections.Generic.EqualityComparer`1", "System.Collections.Generic.IEnumerable`1",
        "System.Collections.Generic.IEnumerator`1", "System.Collections.Generic.IList`1",
        "System.Collections.Generic.List`1", "System.Collections.IEnumerable", "System.Collections.IEnumerator",
        "System.Environment", "System.Func`2", "System.Func`3", "System.GC", "System.InvalidOperationException",
        "System.Linq.Enumerable", "System.Math", "System.MemoryExtensions", "System.NotSupportedException",
        "System.ReadOnlySpan`1", "System.Runtime.CompilerServices.InlineArrayAttribute",
        "System.Runtime.CompilerServices.MethodImplAttribute", "System.Runtime.CompilerServices.MethodImplOptions",
        "System.Runtime.CompilerServices.RuntimeFeature", "System.Runtime.CompilerServices.Unsafe",
        "System.Runtime.InteropServices.CollectionsMarshal", "System.Runtime.InteropServices.LayoutKind",
        "System.Runtime.InteropServices.RuntimeInformation", "System.Runtime.InteropServices.StructLayoutAttribute",
        "System.Span`1", "System.Threading.Interlocked", "System.Threading.Volatile",
    ];
}
