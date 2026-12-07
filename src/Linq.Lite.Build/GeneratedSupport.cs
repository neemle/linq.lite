// Support types emitted next to the generated helpers, only when a helper uses them.
// They are compiled in an explicit nullable context whatever the project says (the generated file counts as generated code, which is oblivious by default), so they must be free of
// nullable warnings in a project that enables annotations and treats warnings as errors: the trial compilation of every site rejects a nullable warning (CS86xx) in them, and
// tests/StrictAudit/SupportProbe builds them through the real targets with Nullable and TreatWarningsAsErrors.
internal static class GeneratedSupport
{
    private const string Group = "internal sealed class LinqLiteGroup<K,V> : global::System.Linq.IGrouping<K,V> { private readonly global::System.Collections.Generic.List<V> values = new(); public K Key { get; } internal LinqLiteGroup(K key) { Key = key; } internal void Add(V value) => values.Add(value); public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() => values.GetEnumerator(); global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }";

    // Port of System.Linq.Lookup / Grouping, dotnet/runtime v10.0.0, MIT (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md (the BCL's own structure and call order): hash chains over a table that starts at seven slots and grows to 2n+1, groups on a circular list in first-occurrence
    // order, a null key hashing to 0 without a comparer call, the comparer called as Equals(existing key, new key), elements in a per-group array that doubles from one. Nothing here calls framework LINQ.
    // The grouping implements only IGrouping: a group reaches user code only as an IEnumerable argument of string.Join or string.Concat, or as the exact-length element array of a GroupBy result selector.
    private const string Grouping = "internal sealed class LinqLiteGrouping<K,V> : global::System.Linq.IGrouping<K,V> { internal K key = default!; internal int hashCode; internal V[] elements = new V[1]; internal int count; internal LinqLiteGrouping<K,V>? hashNext; internal LinqLiteGrouping<K,V>? next; "
        + "internal void Add(V element) { if (elements.Length == count) global::System.Array.Resize(ref elements, checked(count * 2)); elements[count] = element; count++; } "
        + "internal void Trim() { if (elements.Length != count) global::System.Array.Resize(ref elements, count); } public K Key => key; "
        + "public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() { for (int i = 0; i < count; i++) yield return elements[i]; } global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }";

    private const string Lookup = "internal sealed class LinqLiteLookup<K,V> { private readonly global::System.Collections.Generic.IEqualityComparer<K> comparer; private LinqLiteGrouping<K,V>?[] groupings; private LinqLiteGrouping<K,V>? lastGrouping; private int count; "
        + "internal LinqLiteLookup(global::System.Collections.Generic.IEqualityComparer<K>? comparer) { this.comparer = comparer ?? global::System.Collections.Generic.EqualityComparer<K>.Default; groupings = new LinqLiteGrouping<K,V>?[7]; } internal int Count => count; "
        + "private int HashOf(K key) => key == null ? 0 : comparer.GetHashCode(key) & 0x7FFFFFFF; "
        + "internal LinqLiteGrouping<K,V>? GetGrouping(K key, bool create) { int hashCode = HashOf(key); for (var g = groupings[hashCode % groupings.Length]; g != null; g = g.hashNext) if (g.hashCode == hashCode && comparer.Equals(g.key, key)) return g; if (!create) return null; "
        + "if (count == groupings.Length) Resize(); int index = hashCode % groupings.Length; var created = new LinqLiteGrouping<K,V>(); created.key = key; created.hashCode = hashCode; created.hashNext = groupings[index]; groupings[index] = created; "
        + "if (lastGrouping == null) created.next = created; else { created.next = lastGrouping.next; lastGrouping.next = created; } lastGrouping = created; count++; return created; } "
        + "private void Resize() { int newSize = checked(count * 2 + 1); var newGroupings = new LinqLiteGrouping<K,V>?[newSize]; var g = lastGrouping!; do { g = g.next!; int index = g.hashCode % newSize; g.hashNext = newGroupings[index]; newGroupings[index] = g; } while (g != lastGrouping); groupings = newGroupings; } "
        + "public Enumerator GetEnumerator() => new Enumerator(lastGrouping); internal struct Enumerator { private readonly LinqLiteGrouping<K,V>? last; private LinqLiteGrouping<K,V>? current; private bool started; internal Enumerator(LinqLiteGrouping<K,V>? last) { this.last = last; current = null; started = false; } "
        + "public LinqLiteGrouping<K,V> Current => current!; public bool MoveNext() { if (last == null) return false; if (!started) { started = true; current = last.next; return true; } if (current == last) return false; current = current!.next; return true; } } }";

    // Pooled growth buffer: ToArray allocates only the exact result array (plain List growth allocates about 4x the result).
    private const string ArrayBuilder = "internal struct LinqLiteArrayBuilder<T> { private T[]? buffer; private int count; public LinqLiteArrayBuilder() { buffer = null; count = 0; } public void Add(T value) { if (buffer == null || count == buffer.Length) Grow(); buffer![count++] = value; } private void Grow() { var bigger = global::System.Buffers.ArrayPool<T>.Shared.Rent(buffer == null ? 32 : buffer.Length * 2); if (buffer != null) { global::System.Array.Copy(buffer, bigger, count); Release(buffer); } buffer = bigger; } private static void Release(T[] array) => global::System.Buffers.ArrayPool<T>.Shared.Return(array, global::System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<T>()); public void Dispose() { var held = buffer; buffer = null; if (held != null) Release(held); } public T[] ToArray() { var result = count == 0 ? global::System.Array.Empty<T>() : new T[count]; if (count != 0) global::System.Array.Copy(buffer!, result, count); Dispose(); return result; } }";

    // String and character literals (a user's own text, now that lambda bodies live in the helpers) are not code: a literal that spells a support type must not pull that type into the assembly.
    private static readonly System.Text.RegularExpressions.Regex Literals = new("@\"(?:[^\"]|\"\")*\"|\"(?:[^\"\\\\]|\\\\.)*\"|'(?:[^'\\\\]|\\\\.)+'", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // The cheap test first (most helpers do not hold the spelling at all), the literal-free test only for the helpers that do.
    private static bool Uses(string helper, string spelling) => helper.Contains(spelling, StringComparison.Ordinal) && Literals.Replace(helper, "\"\"").Contains(spelling, StringComparison.Ordinal);

    internal static string For(IReadOnlyCollection<string> helpers)
    {
        var text = "";
        if (helpers.Any(h => Uses(h, "global::LinqLiteGroup<"))) text += Group + " ";
        if (helpers.Any(h => Uses(h, "global::LinqLiteLookup<"))) text += Grouping + " " + Lookup + " ";
        if (helpers.Any(h => Uses(h, "global::LinqLiteArrayBuilder<"))) text += ArrayBuilder + " ";
        // The helpers that follow keep the oblivious context they always had.
        return text.Length == 0 ? text : "\n#nullable enable\n" + text + "\n#nullable disable\n";
    }
}
