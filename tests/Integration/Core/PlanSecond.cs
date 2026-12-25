using System.Collections;

namespace LinqLite.Integration.Tests;

// The second sequence of SequenceEqual: a collection, not a list, that logs whether it is counted or walked.
internal sealed class PlanSecond<T>(PlanWorld world, List<T> items) : ICollection<T>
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

    public IEnumerator<T> GetEnumerator()
    {
        world.Log.Add("enumerated");
        return Walked();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Contains(T item) => items.Contains(item);

    public void CopyTo(T[] array, int arrayIndex)
    {
        world.Log.Add("copied");
        items.CopyTo(array, arrayIndex);
    }

    public void Add(T item) => throw new NotSupportedException();

    public void Clear() => throw new NotSupportedException();

    public bool Remove(T item) => throw new NotSupportedException();

    private IEnumerator<T> Walked()
    {
        try
        {
            foreach (var item in items)
            {
                world.Log.Add("pulled " + item);
                yield return item;
            }
        }
        finally
        {
            world.Log.Add("disposed");
        }
    }
}
