using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Support for the batch 13 cases (section 803 minor items): instrumented collection, user-defined conversion, pooled-key probe.
// The rows below are plain loops on purpose: they are not query sites, so they cannot shift the pinned status table.

// An ICollection<T> that logs which access the BCL used (Count, CopyTo or the enumerator).
internal sealed class TracedCollection<T> : ICollection<T>
{
    private readonly string name;
    private readonly T[] items;
    internal TracedCollection(string name, params T[] items) { this.name = name; this.items = items; }
    public int Count { get { FamilyLog.Log.Add(name + ":count"); return items.Length; } }
    public bool IsReadOnly => true;
    public void CopyTo(T[] array, int arrayIndex) { FamilyLog.Log.Add(name + ":copy"); items.CopyTo(array, arrayIndex); }
    public IEnumerator<T> GetEnumerator() { FamilyLog.Log.Add(name + ":get"); return ((IEnumerable<T>)items).GetEnumerator(); }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public void Add(T item) => throw new NotSupportedException();
    public void Clear() => throw new NotSupportedException();
    public bool Contains(T item) { FamilyLog.Log.Add(name + ":contains"); return Array.IndexOf(items, item) >= 0; }
    public bool Remove(T item) => throw new NotSupportedException();
}

// A user-defined implicit conversion to int that counts how often it runs (A-F3/B-F3: the BCL converts an argument only when its call is reached).
internal sealed class CountedInt
{
    internal static int Calls;
    private readonly int value;
    internal CountedInt(int value) { this.value = value; }
    public static implicit operator int(CountedInt counted) { Calls++; return counted.value; }
}

internal static partial class Program
{
    static string Show(object value)
    {
        if (value is IEnumerable sequence && value is not string)
        {
            var text = new StringBuilder("[");
            foreach (var item in sequence) text.Append(Show(item)).Append(',');
            return text.Append(']').ToString();
        }
        return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "<null>";
    }

    static async System.Threading.Tasks.Task<string> AsyncCase(int[] source)
    {
        var list = await source.ToAsyncEnumerable().Where(x => x > 1).Select(x => x * 2).ToListAsync(); // fallback
        return Show(list);
    }

    static int LocalFunctionCase(int[] source)
    {
        int Count(int[] values) => values.Where(x => x > 1).Count();
        return Count(source);
    }

    // A key selector that throws after it filled part of the pooled key array, and a sort that finishes: the BCL sorts with plain arrays, so every pool the rewrite may have used for short keys (short[] for the
    // comparison sort, long[] for the packed sort of one integral key) must hold only zeros afterwards, on the abandoned path and on the normal path.
    static string RentedKeysAfterThrow(short[] source)
    {
        try { source.OrderBy(x => x == 9 ? throw new ReviewProbe() : (short)(x + 1000)).ToArray(); }
        catch (ReviewProbe) { }
        var ordered = source.Where(x => x != 9).OrderBy(x => (short)(x + 1000)).ToArray();
        var shorts = ArrayPool<short>.Shared.Rent(5);
        var longs = ArrayPool<long>.Shared.Rent(5);
        var dirty = 0;
        for (var i = 0; i < shorts.Length; i++) if (shorts[i] != 0) dirty++;
        for (var i = 0; i < longs.Length; i++) if (longs[i] != 0) dirty++;
        ArrayPool<short>.Shared.Return(shorts, true);
        ArrayPool<long>.Shared.Return(longs, true);
        return "dirty=" + dirty + ",sorted=" + ordered.Length;
    }
}

// The IList<T> flavour: Select, Skip and Take iterators of the BCL know its count without enumerating.
internal sealed class TracedList<T> : IList<T>
{
    private readonly string name;
    private readonly T[] items;
    internal TracedList(string name, params T[] items) { this.name = name; this.items = items; }
    public int Count { get { FamilyLog.Log.Add(name + ":count"); return items.Length; } }
    public bool IsReadOnly => true;
    public T this[int index] { get { FamilyLog.Log.Add(name + ":item" + index); return items[index]; } set => throw new NotSupportedException(); }
    public void CopyTo(T[] array, int arrayIndex) { FamilyLog.Log.Add(name + ":copy"); items.CopyTo(array, arrayIndex); }
    public IEnumerator<T> GetEnumerator() { FamilyLog.Log.Add(name + ":get"); return ((IEnumerable<T>)items).GetEnumerator(); }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public int IndexOf(T item) => Array.IndexOf(items, item);
    public bool Contains(T item) { FamilyLog.Log.Add(name + ":contains"); return Array.IndexOf(items, item) >= 0; }
    public void Add(T item) => throw new NotSupportedException();
    public void Insert(int index, T item) => throw new NotSupportedException();
    public void RemoveAt(int index) => throw new NotSupportedException();
    public void Clear() => throw new NotSupportedException();
    public bool Remove(T item) => throw new NotSupportedException();
}
