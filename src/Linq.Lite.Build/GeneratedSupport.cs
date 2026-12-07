// Support types emitted next to the generated helpers, only when a helper uses them.
internal static class GeneratedSupport
{
    private const string Group = "internal sealed class LinqLiteGroup<K,V> : global::System.Linq.IGrouping<K,V> { private readonly global::System.Collections.Generic.List<V> values = new(); public K Key { get; } internal LinqLiteGroup(K key) { Key = key; } internal void Add(V value) => values.Add(value); public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() => values.GetEnumerator(); global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }";

    // Port of System.Linq.Lookup / Grouping (the BCL's own structure and call order): hash chains over a prime-sized table that grows to 2n+1, groups kept in first-occurrence order on a circular list,
    // a null key hashing to 0 without a comparer call, the comparer called as Equals(existing key, new key), elements in a per-group array that doubles from one. Nothing here calls framework LINQ.
    private const string Grouping = "internal sealed class LinqLiteGrouping<K,V> : global::System.Linq.IGrouping<K,V>, global::System.Collections.Generic.IList<V> { internal K key = default!; internal int hashCode; internal V[] elements = new V[1]; internal int count; internal LinqLiteGrouping<K,V>? hashNext; internal LinqLiteGrouping<K,V>? next; "
        + "internal void Add(V element) { if (elements.Length == count) global::System.Array.Resize(ref elements, checked(count * 2)); elements[count] = element; count++; } public K Key => key; "
        + "public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() { for (int i = 0; i < count; i++) yield return elements[i]; } global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); "
        + "int global::System.Collections.Generic.ICollection<V>.Count => count; bool global::System.Collections.Generic.ICollection<V>.IsReadOnly => true; void global::System.Collections.Generic.ICollection<V>.Add(V item) => throw new global::System.NotSupportedException(); void global::System.Collections.Generic.ICollection<V>.Clear() => throw new global::System.NotSupportedException(); "
        + "bool global::System.Collections.Generic.ICollection<V>.Contains(V item) => global::System.Array.IndexOf(elements, item, 0, count) >= 0; void global::System.Collections.Generic.ICollection<V>.CopyTo(V[] array, int arrayIndex) => global::System.Array.Copy(elements, 0, array, arrayIndex, count); bool global::System.Collections.Generic.ICollection<V>.Remove(V item) => throw new global::System.NotSupportedException(); "
        + "int global::System.Collections.Generic.IList<V>.IndexOf(V item) => global::System.Array.IndexOf(elements, item, 0, count); void global::System.Collections.Generic.IList<V>.Insert(int index, V item) => throw new global::System.NotSupportedException(); void global::System.Collections.Generic.IList<V>.RemoveAt(int index) => throw new global::System.NotSupportedException(); "
        + "V global::System.Collections.Generic.IList<V>.this[int index] { get { if ((uint)index >= (uint)count) throw new global::System.ArgumentOutOfRangeException(nameof(index)); return elements[index]; } set => throw new global::System.NotSupportedException(); } }";

    private const string Lookup = "internal sealed class LinqLiteLookup<K,V> { private readonly global::System.Collections.Generic.IEqualityComparer<K> comparer; private LinqLiteGrouping<K,V>[] groupings; private LinqLiteGrouping<K,V>? lastGrouping; private int count; "
        + "internal LinqLiteLookup(global::System.Collections.Generic.IEqualityComparer<K>? comparer) { this.comparer = comparer ?? global::System.Collections.Generic.EqualityComparer<K>.Default; groupings = new LinqLiteGrouping<K,V>[7]; } internal int Count => count; "
        + "private int HashOf(K key) => key == null ? 0 : comparer.GetHashCode(key) & 0x7FFFFFFF; "
        + "internal LinqLiteGrouping<K,V>? GetGrouping(K key, bool create) { int hashCode = HashOf(key); for (var g = groupings[hashCode % groupings.Length]; g != null; g = g.hashNext) if (g.hashCode == hashCode && comparer.Equals(g.key, key)) return g; if (!create) return null; "
        + "if (count == groupings.Length) Resize(); int index = hashCode % groupings.Length; var created = new LinqLiteGrouping<K,V>(); created.key = key; created.hashCode = hashCode; created.hashNext = groupings[index]; groupings[index] = created; "
        + "if (lastGrouping == null) created.next = created; else { created.next = lastGrouping.next; lastGrouping.next = created; } lastGrouping = created; count++; return created; } "
        + "private void Resize() { int newSize = checked(count * 2 + 1); var newGroupings = new LinqLiteGrouping<K,V>[newSize]; var g = lastGrouping!; do { g = g.next!; int index = g.hashCode % newSize; g.hashNext = newGroupings[index]; newGroupings[index] = g; } while (g != lastGrouping); groupings = newGroupings; } "
        + "public Enumerator GetEnumerator() => new Enumerator(lastGrouping); internal struct Enumerator { private readonly LinqLiteGrouping<K,V>? last; private LinqLiteGrouping<K,V>? current; private bool started; internal Enumerator(LinqLiteGrouping<K,V>? last) { this.last = last; current = null; started = false; } "
        + "public LinqLiteGrouping<K,V> Current => current!; public bool MoveNext() { if (last == null) return false; if (!started) { started = true; current = last.next; return true; } if (current == last) return false; current = current!.next; return true; } } }";

    // Pooled growth buffer: ToArray allocates only the exact result array (plain List growth allocates about 4x the result).
    private const string ArrayBuilder = "internal struct LinqLiteArrayBuilder<T> { private T[] buffer; private int count; public LinqLiteArrayBuilder() { buffer = null!; count = 0; } public void Add(T value) { if (buffer == null || count == buffer.Length) Grow(); buffer[count++] = value; } private void Grow() { var bigger = global::System.Buffers.ArrayPool<T>.Shared.Rent(buffer == null ? 32 : buffer.Length * 2); if (buffer != null) { global::System.Array.Copy(buffer, bigger, count); Release(buffer); } buffer = bigger; } private static void Release(T[] array) => global::System.Buffers.ArrayPool<T>.Shared.Return(array, global::System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<T>()); public void Dispose() { var held = buffer; buffer = null!; if (held != null) Release(held); } public T[] ToArray() { var result = count == 0 ? global::System.Array.Empty<T>() : new T[count]; if (count != 0) global::System.Array.Copy(buffer, result, count); Dispose(); return result; } }";

    internal static string For(IReadOnlyCollection<string> helpers)
    {
        var text = "";
        if (helpers.Any(h => h.Contains("global::LinqLiteGroup<", StringComparison.Ordinal))) text += Group + " ";
        if (helpers.Any(h => h.Contains("global::LinqLiteLookup<", StringComparison.Ordinal))) text += Grouping + " " + Lookup + " ";
        if (helpers.Any(h => h.Contains("global::LinqLiteArrayBuilder<", StringComparison.Ordinal))) text += ArrayBuilder + " ";
        return text;
    }
}
