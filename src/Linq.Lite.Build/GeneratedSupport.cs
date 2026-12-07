// Support types emitted next to the generated helpers, only when a helper uses them.
internal static class GeneratedSupport
{
    private const string Group = "internal sealed class LinqLiteGroup<K,V> : global::System.Linq.IGrouping<K,V> { private readonly global::System.Collections.Generic.List<V> values = new(); public K Key { get; } internal LinqLiteGroup(K key) { Key = key; } internal void Add(V value) => values.Add(value); public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() => values.GetEnumerator(); global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }";

    // Pooled growth buffer: ToArray allocates only the exact result array (plain List growth allocates about 4x the result).
    private const string ArrayBuilder = "internal struct LinqLiteArrayBuilder<T> { private T[] buffer; private int count; public LinqLiteArrayBuilder() { buffer = null!; count = 0; } public void Add(T value) { if (buffer == null || count == buffer.Length) Grow(); buffer[count++] = value; } private void Grow() { var bigger = global::System.Buffers.ArrayPool<T>.Shared.Rent(buffer == null ? 32 : buffer.Length * 2); if (buffer != null) { global::System.Array.Copy(buffer, bigger, count); Release(buffer); } buffer = bigger; } private static void Release(T[] array) => global::System.Buffers.ArrayPool<T>.Shared.Return(array, global::System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<T>()); public void Dispose() { var held = buffer; buffer = null!; if (held != null) Release(held); } public T[] ToArray() { var result = count == 0 ? global::System.Array.Empty<T>() : new T[count]; if (count != 0) global::System.Array.Copy(buffer, result, count); Dispose(); return result; } }";

    internal static string For(IReadOnlyCollection<string> helpers)
    {
        var text = "";
        if (helpers.Any(h => h.Contains("global::LinqLiteGroup<", StringComparison.Ordinal))) text += Group + " ";
        if (helpers.Any(h => h.Contains("global::LinqLiteArrayBuilder<", StringComparison.Ordinal))) text += ArrayBuilder + " ";
        return text;
    }
}
