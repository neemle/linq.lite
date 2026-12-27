using System.Collections;

namespace LinqLite.Integration.Tests;

// The second sequence of SequenceEqual as a list, which logs whether it is counted, read by position or walked.
internal sealed class PlanSecondList<T>(PlanWorld world, List<T> items) : IList<T>
{
    public int Count
    {
        get
        {
            world.Log.Add("counted");
            return items.Count;
        }
    }

    public bool IsReadOnly => true;

    public T this[int index]
    {
        get
        {
            world.Log.Add("read " + index);
            return items[index];
        }

        set => throw new NotSupportedException();
    }

    public IEnumerator<T> GetEnumerator()
    {
        world.Log.Add("enumerated");
        return items.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(T item) => items.Contains(item);

    public int IndexOf(T item) => items.IndexOf(item);

    public void CopyTo(T[] array, int arrayIndex) => items.CopyTo(array, arrayIndex);

    public void Add(T item) => throw new NotSupportedException();

    public void Clear() => throw new NotSupportedException();

    public void Insert(int index, T item) => throw new NotSupportedException();

    public bool Remove(T item) => throw new NotSupportedException();

    public void RemoveAt(int index) => throw new NotSupportedException();
}
