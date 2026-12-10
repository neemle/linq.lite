using System.ComponentModel;

namespace Neemle.LinqLite;

[EditorBrowsable(EditorBrowsableState.Never)]
public struct StageValues
{
    private struct Entry
    {
        internal int Index;
        internal object? Value;
    }

    private Entry first, second;
    private Entry[]? head, tail, reading;
    private int count, filled, taken, readAt, nullAt;

    public static StageValues Create() => default;

    public StageValues Put<T>(int index, T value)
    {
        Add(index, value);
        return this;
    }

    public StageValues PutArray<T>(int index, T[]? value)
    {
        if (value == null || value.Length != 0) Add(index, value);
        return this;
    }

    public StageValues NotNull(int index, string name)
    {
        if (nullAt == index + 1) throw new ArgumentNullException(name);
        return this;
    }

    public T Get<T>(int index)
    {
        Take(index, out var value);
        return (T)value!;
    }

    public T[] GetArray<T>(int index) => Take(index, out var value) ? (T[])value! : Array.Empty<T>();

    private void Add(int index, object? value)
    {
        if (value == null && nullAt == 0) nullAt = index + 1;
        var entry = new Entry { Index = index, Value = value };
        if (count == 0) first = entry;
        else if (count == 1) second = entry;
        else Overflow(entry);
        count++;
    }

    private void Overflow(Entry entry)
    {
        if (tail == null) head = tail = new Entry[3];
        else if (filled == tail.Length - 1)
        {
            var next = new Entry[(tail.Length - 1) * 2 + 1];
            tail[filled].Value = next;
            tail = next;
            filled = 0;
        }
        tail[filled++] = entry;
    }

    private bool Take(int index, out object? value)
    {
        value = null;
        if (taken >= count) return false;
        var entry = Next();
        if (entry.Index != index) return false;
        taken++;
        if (taken > 2) readAt++;
        value = entry.Value;
        return true;
    }

    private Entry Next()
    {
        if (taken == 0) return first;
        if (taken == 1) return second;
        reading ??= head;
        if (readAt == reading!.Length - 1)
        {
            reading = (Entry[])reading[readAt].Value!;
            readAt = 0;
        }
        return reading[readAt];
    }
}
