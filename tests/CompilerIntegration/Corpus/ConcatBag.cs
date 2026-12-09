using System;
using System.Collections;
using System.Collections.Generic;

internal sealed class ConcatBag(string name, string mode, params int[] items) : IList<int>
{
    private readonly string name = name;
    private readonly string mode = mode;
    private readonly int[] items = items;
    private int disposals;

    public int Count
    {
        get
        {
            FamilyLog.Log.Add(name + ":count");
            return mode == "count" ? int.MaxValue : items.Length;
        }
    }

    public bool IsReadOnly => true;

    public int this[int index]
    {
        get
        {
            FamilyLog.Log.Add(name + ":item" + index);
            return items[index];
        }
        set => throw new NotSupportedException();
    }

    public IEnumerator<int> GetEnumerator()
    {
        FamilyLog.Log.Add(name + ":get");
        if (mode == "enumerator") throw new InvalidOperationException(name + " get");
        return new Cursor(this);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(int item)
    {
        FamilyLog.Log.Add(name + ":contains");
        return Array.IndexOf(items, item) >= 0;
    }

    public int IndexOf(int item) => Array.IndexOf(items, item);

    public void CopyTo(int[] array, int index)
    {
        FamilyLog.Log.Add(name + ":copy" + index);
        items.CopyTo(array, index);
    }

    public void Add(int item) => throw new NotSupportedException();

    public void Clear() => throw new NotSupportedException();

    public bool Remove(int item) => throw new NotSupportedException();

    public void Insert(int index, int item) => throw new NotSupportedException();

    public void RemoveAt(int index) => throw new NotSupportedException();

    private sealed class Cursor(ConcatBag owner) : IEnumerator<int>
    {
        private int index = -1;

        public int Current => owner.items[index];

        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            index++;
            FamilyLog.Log.Add(owner.name + ":next" + index);
            if (owner.mode == "movenext" && index == 1) throw new InvalidOperationException(owner.name + " next");
            return index < owner.items.Length;
        }

        public void Reset() => index = -1;

        public void Dispose()
        {
            owner.disposals++;
            FamilyLog.Log.Add(owner.name + ":dispose" + owner.disposals);
            if (owner.mode != "dispose") return;
            throw new InvalidOperationException(owner.name + " dispose " + owner.disposals);
        }
    }
}
