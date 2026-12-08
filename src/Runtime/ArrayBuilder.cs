using System.Buffers;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Neemle.LinqLite;

// The growth buffer behind ToArray of a stream (Runtime type of the LINQ-100 design, 17.3; today's LinqLiteArrayBuilder of GeneratedSupport.cs). The BCL's ToArray of a sequence that is no collection
// collects the items in a SegmentedArrayBuilder and copies them into one array of the exact length (ToCollection.cs); how it grows is not observable (design 12, F6), so this type grows by renting from the shared pool
// and the only allocation left is the result array itself, where a List<T> would allocate about four times the result on the way.
//
// A data structure and nothing else (design 15.2, rule 4): it takes no delegate and calls no user code. It is a mutable struct that the emitted code holds in one local and never copies; it does not implement
// IDisposable on purpose (a `using` variable is read-only, so Add on it would work on a copy). The emitted code calls Dispose in a finally block, and ToArray disposes as well.
[EditorBrowsable(EditorBrowsableState.Never)]
public struct ArrayBuilder<T>
{
    private const int FirstCapacity = 32;

    private T[]? buffer;
    private int count;

    public ArrayBuilder()
    {
        buffer = null;
        count = 0;
    }

    public void Add(T value)
    {
        if (buffer == null || count == buffer.Length) Grow();
        buffer![count++] = value;
    }

    private void Grow()
    {
        int next = buffer == null ? FirstCapacity : (int)Math.Min((long)buffer.Length * 2, Array.MaxLength);
        if (buffer != null && next <= buffer.Length) throw new OutOfMemoryException();
        var bigger = ArrayPool<T>.Shared.Rent(next);
        if (buffer != null)
        {
            Array.Copy(buffer, bigger, count);
            Release(buffer);
        }
        buffer = bigger;
    }

    // An array that holds references goes back cleared, so the pool never keeps the items alive.
    private static void Release(T[] array) => ArrayPool<T>.Shared.Return(array, RuntimeHelpers.IsReferenceOrContainsReferences<T>());

    // Gives the buffer back to the pool. Safe to call again, and after ToArray.
    public void Dispose()
    {
        var held = buffer;
        buffer = null;
        count = 0;
        if (held != null) Release(held);
    }

    // The items as one array of exactly their number (the shared empty array when there are none), and the buffer back to the pool.
    public T[] ToArray()
    {
        var result = count == 0 ? Array.Empty<T>() : new T[count];
        if (count != 0) Array.Copy(buffer!, result, count);
        Dispose();
        return result;
    }

    // The items as a List whose capacity is exactly their number (what the BCL's builder `ToList` gives: the list object and one array of that size), and the buffer back to the pool.
    public List<T> ToList()
    {
        var result = new List<T>(count);
        if (count != 0)
        {
            CollectionsMarshal.SetCount(result, count);
            new ReadOnlySpan<T>(buffer, 0, count).CopyTo(CollectionsMarshal.AsSpan(result));
        }
        Dispose();
        return result;
    }

    // The same with room for `extra` more items after them (the BCL's own sizing when the result is appended to), and the buffer back to the pool.
    public T[] ToArray(int extra)
    {
        var result = new T[count + extra];
        if (count != 0) Array.Copy(buffer!, result, count);
        Dispose();
        return result;
    }
}
