// Support types emitted next to the generated helpers, only when a helper uses them.
internal static class GeneratedSupport
{
    private const string Group = "internal sealed class LinqLiteGroup<K,V> : global::System.Linq.IGrouping<K,V> { private readonly global::System.Collections.Generic.List<V> values = new(); public K Key { get; } internal LinqLiteGroup(K key) { Key = key; } internal void Add(V value) => values.Add(value); public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() => values.GetEnumerator(); global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }";

    // Pooled growth buffer: ToArray allocates only the exact result array (plain List growth allocates about 4x the result).
    private const string ArrayBuilder = "internal struct LinqLiteArrayBuilder<T> { private T[] buffer; private int count; public LinqLiteArrayBuilder() { buffer = global::System.Buffers.ArrayPool<T>.Shared.Rent(32); count = 0; } public void Add(T value) { if (count == buffer.Length) Grow(); buffer[count++] = value; } private void Grow() { var bigger = global::System.Buffers.ArrayPool<T>.Shared.Rent(buffer.Length * 2); global::System.Array.Copy(buffer, bigger, count); Release(buffer); buffer = bigger; } private static void Release(T[] array) => global::System.Buffers.ArrayPool<T>.Shared.Return(array, global::System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<T>()); public T[] ToArray() { var result = count == 0 ? global::System.Array.Empty<T>() : new T[count]; if (count != 0) global::System.Array.Copy(buffer, result, count); Release(buffer); buffer = null!; return result; } }";

    internal static string For(IReadOnlyCollection<string> helpers)
    {
        var text = "";
        if (helpers.Any(h => h.Contains("global::LinqLiteGroup<", StringComparison.Ordinal))) text += Group + " ";
        if (helpers.Any(h => h.Contains("global::LinqLiteArrayBuilder<", StringComparison.Ordinal))) text += ArrayBuilder + " ";
        return text;
    }
}
