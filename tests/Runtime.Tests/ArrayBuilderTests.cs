using System.Buffers;
using Neemle.LinqLite;

// Unit tests of the Runtime ArrayBuilder (LINQ-100, lane B1; taken from draft #72 and written as checks of this project's own runner, which has no test-framework package). The type is a data structure: the tests check what the emitted code
// relies on (exact result, empty result, extra room, repeated disposal, no item kept by the pool).
internal static class ArrayBuilderTests
{
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

    private static bool SameItems<T>(IEnumerable<T> expected, IEnumerable<T> actual) where T : IEquatable<T> => expected.SequenceEqual(actual);

    internal static void CollectsAcrossGrowth()
    {
        foreach (var n in new[] { 0, 1, 31, 32, 33, 64, 65, 1000, 5000 })
        {
            var builder = new ArrayBuilder<int>();
            for (var i = 0; i < n; i++) builder.Add(i * 3);
            var result = builder.ToArray();
            Require(result.Length == n, $"{n} items gave {result.Length}");
            for (var i = 0; i < n; i++) Require(result[i] == i * 3, $"item {i} of {n}");
        }
        var viaDefault = default(ArrayBuilder<int>);
        viaDefault.Add(7);
        Require(SameItems([7], viaDefault.ToArray()), "a default builder did not collect");
    }

    internal static void NoItemIsTheSharedEmptyArray()
    {
        var builder = new ArrayBuilder<string>();
        Require(ReferenceEquals(Array.Empty<string>(), builder.ToArray()), "an empty builder allocated an array");
        var viaDefault = default(ArrayBuilder<string>);
        Require(ReferenceEquals(Array.Empty<string>(), viaDefault.ToArray()), "an empty default builder allocated an array");
    }

    internal static void ExtraRoom()
    {
        var builder = new ArrayBuilder<int>();
        for (var i = 1; i <= 40; i++) builder.Add(i);
        var result = builder.ToArray(3);
        Require(result.Length == 43 && SameItems(Enumerable.Range(1, 40), result.Take(40)) && result.Skip(40).All(x => x == 0), "the extra room is not after the items");
        var none = new ArrayBuilder<int>();
        Require(none.ToArray(2).Length == 2, "extra room of an empty builder");
        var zero = new ArrayBuilder<int>();
        zero.Add(5);
        Require(SameItems([5], zero.ToArray(0)), "extra room of zero");
    }

    internal static void RepeatedDispose()
    {
        var builder = new ArrayBuilder<int>();
        builder.Add(1);
        builder.Add(2);
        Require(SameItems([1, 2], builder.ToArray()), "the items");
        builder.Dispose();
        builder.Dispose();
        Require(ReferenceEquals(Array.Empty<int>(), builder.ToArray()), "a disposed builder is empty");
        builder.Add(9);
        Require(SameItems([9], builder.ToArray()), "a disposed builder can be used again");
    }

    internal static void FinallyReturnsTheBuffer()
    {
        var builder = new ArrayBuilder<int>();
        try
        {
            try
            {
                for (var i = 0; i < 100; i++) { if (i == 50) throw new InvalidOperationException("selector"); builder.Add(i); }
            }
            finally { builder.Dispose(); }
        }
        catch (InvalidOperationException) { }
        Require(ReferenceEquals(Array.Empty<int>(), builder.ToArray()), "the buffer was not returned when the loop threw");
    }

    internal static void PoolKeepsNoReference()
    {
        var builder = new ArrayBuilder<string>();
        for (var i = 0; i < 100; i++) builder.Add("item " + i);
        builder.Dispose();
        var rented = ArrayPool<string>.Shared.Rent(128);
        try { Require(rented.All(x => x == null), "the pool kept an item"); }
        finally { ArrayPool<string>.Shared.Return(rented, true); }
    }

    internal static void TuplesKeepOrder()
    {
        var builder = new ArrayBuilder<(int, string)>();
        for (var i = 0; i < 70; i++) builder.Add((i, "v" + i));
        var result = builder.ToArray();
        Require(result.Length == 70 && result[69] == (69, "v69") && result[0] == (0, "v0"), "tuples are not kept in order");
    }

    internal static void ToListHasExactlyTheItemsAndCapacity()
    {
        foreach (var n in new[] { 0, 1, 31, 32, 33, 100 })
        {
            var builder = new ArrayBuilder<int>();
            for (var i = 0; i < n; i++) builder.Add(i + 1);
            var list = builder.ToList();
            Require(list.Count == n && list.Capacity == n && list.SequenceEqual(Enumerable.Range(1, n)), $"{n} items: count {list.Count}, capacity {list.Capacity}");
            Require(ReferenceEquals(Array.Empty<int>(), builder.ToArray()), "ToList did not give the buffer back");
        }
    }
}
