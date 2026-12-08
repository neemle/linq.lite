// Support types emitted next to the generated helpers, only when a helper uses them: the group objects.
// (Layout of the support text: GeneratedSupport.cs picks the types a helper uses; each type has its own file, GeneratedSupport.<Type>.cs.)
internal static partial class GeneratedSupport
{
    // The group of the deferred GroupBy over int and long keys (DeferredPlanner): a key and a List of the elements in encounter order, enumerated through the list's own enumerator.
    private const string Group = """
internal sealed class LinqLiteGroup<K,V> : global::System.Linq.IGrouping<K,V> { private readonly global::System.Collections.Generic.List<V> values = new(); public K Key { get; } internal LinqLiteGroup(K key) { Key = key; } internal void Add(V value) => values.Add(value); public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() => values.GetEnumerator(); global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }
""";

    // Port of System.Linq.Lookup / Grouping, dotnet/runtime v10.0.0, MIT (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md (the BCL's own structure and call order): hash chains over a table that starts at seven slots and grows to 2n+1, groups on a circular list in first-occurrence
    // order, a null key hashing to 0 without a comparer call, the comparer called as Equals(existing key, new key), elements in a per-group array that doubles from one. Nothing here calls framework LINQ.
    // The grouping implements only IGrouping: a group reaches user code only as an IEnumerable argument of string.Join or string.Concat, or as the exact-length element array of a GroupBy result selector.
    // (The partial array enumerator is part of the same text: the grouping enumerates its filled prefix with it, as the BCL's PartialArrayEnumerator does.)
    private const string Grouping = """
internal sealed class LinqLiteGrouping<K,V> : global::System.Linq.IGrouping<K,V>, global::System.Collections.Generic.IList<V> { internal K key = default!; internal int hashCode; internal V[] elements = new V[1]; internal int count; internal LinqLiteGrouping<K,V>? hashNext; internal LinqLiteGrouping<K,V>? next; 
internal void Add(V element) { if (elements.Length == count) global::System.Array.Resize(ref elements, checked(count * 2)); elements[count] = element; count++; } 
internal void Trim() { if (elements.Length != count) global::System.Array.Resize(ref elements, count); } public K Key => key; public override string ToString() => "System.Linq.Grouping`2[" + typeof(K).ToString() + "," + typeof(V).ToString() + "]"; 
public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() => new LinqLitePartialArrayEnumerator<V>(elements, count); global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); 
int global::System.Collections.Generic.ICollection<V>.Count => count; bool global::System.Collections.Generic.ICollection<V>.IsReadOnly => true; void global::System.Collections.Generic.ICollection<V>.Add(V item) => throw new global::System.NotSupportedException(); void global::System.Collections.Generic.ICollection<V>.Clear() => throw new global::System.NotSupportedException(); 
bool global::System.Collections.Generic.ICollection<V>.Contains(V item) => global::System.Array.IndexOf(elements, item, 0, count) >= 0; void global::System.Collections.Generic.ICollection<V>.CopyTo(V[] array, int arrayIndex) => global::System.Array.Copy(elements, 0, array, arrayIndex, count); bool global::System.Collections.Generic.ICollection<V>.Remove(V item) => throw new global::System.NotSupportedException(); 
int global::System.Collections.Generic.IList<V>.IndexOf(V item) => global::System.Array.IndexOf(elements, item, 0, count); void global::System.Collections.Generic.IList<V>.Insert(int index, V item) => throw new global::System.NotSupportedException(); void global::System.Collections.Generic.IList<V>.RemoveAt(int index) => throw new global::System.NotSupportedException(); 
V global::System.Collections.Generic.IList<V>.this[int index] { get { if ((uint)index >= (uint)count) throw new global::System.ArgumentOutOfRangeException("index"); return elements[index]; } set => throw new global::System.NotSupportedException(); } } 
internal sealed class LinqLitePartialArrayEnumerator<T> : global::System.Collections.Generic.IEnumerator<T> { private readonly T[] array; private readonly int count; private int index = -1; public LinqLitePartialArrayEnumerator(T[] array, int count) { this.array = array; this.count = count; } 
public bool MoveNext() { if (index + 1 < count) { index++; return true; } return false; } public T Current => array[index]; object? global::System.Collections.IEnumerator.Current => Current; public void Dispose() { } public void Reset() => index = -1; }
""";
}
