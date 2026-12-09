using System.Collections;

internal sealed class FailingList(int[] items, List<string> trace, string mode, string name = "") : IList<int>
{
    private readonly int[] items = items;
    private readonly List<string> trace = trace;
    private readonly string mode = mode;
    private readonly string name = name;
    private int disposals;

    public int Count
    {
        get
        {
            trace.Add(name + "count");
            return mode == "count" ? int.MaxValue : items.Length;
        }
    }

    public bool IsReadOnly => true;

    public int this[int index]
    {
        get
        {
            trace.Add(name + "item" + index);
            return items[index];
        }
        set => throw new NotSupportedException();
    }

    public IEnumerator<int> GetEnumerator()
    {
        trace.Add(name + "get");
        if (mode == "enumerator") throw new InvalidOperationException("get");
        return new Cursor(this);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(int item)
    {
        trace.Add(name + "contains");
        return Array.IndexOf(items, item) >= 0;
    }

    public int IndexOf(int item) => Array.IndexOf(items, item);

    public void CopyTo(int[] array, int index)
    {
        trace.Add(name + "copy" + index);
        items.CopyTo(array, index);
    }

    public void Add(int item) => throw new NotSupportedException();

    public void Clear() => throw new NotSupportedException();

    public bool Remove(int item) => throw new NotSupportedException();

    public void Insert(int index, int item) => throw new NotSupportedException();

    public void RemoveAt(int index) => throw new NotSupportedException();

    private sealed class Cursor(FailingList owner) : IEnumerator<int>
    {
        private int index = -1;

        public int Current => owner.items[index];

        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            index++;
            owner.trace.Add(owner.name + "next" + index);
            if (owner.mode == "movenext" && index == 1) throw new InvalidOperationException("next");
            return index < owner.items.Length;
        }

        public void Reset() => index = -1;

        public void Dispose()
        {
            owner.disposals++;
            owner.trace.Add(owner.name + "dispose" + owner.disposals);
            if (owner.mode == "dispose") throw new InvalidOperationException("dispose " + owner.disposals);
        }
    }
}
