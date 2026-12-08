using System.Buffers;
using Neemle.LinqLite;
using Xunit;

namespace Neemle.LinqLite.Runtime.Tests;

// Unit tests of the Runtime ArrayBuilder (LINQ-100, lane B1). The type is a data structure: the tests check what the emitted code relies on (exact result, empty result, extra room, repeated disposal, no item kept by the pool).
public class ArrayBuilderTests
{
    [Fact]
    public void A_default_builder_collects_across_growth_and_returns_exactly_the_items()
    {
        foreach (var n in new[] { 0, 1, 31, 32, 33, 64, 65, 1000, 5000 })
        {
            var builder = new ArrayBuilder<int>();
            for (var i = 0; i < n; i++) builder.Add(i * 3);
            var result = builder.ToArray();
            Assert.Equal(n, result.Length);
            for (var i = 0; i < n; i++) Assert.Equal(i * 3, result[i]);
        }
        var viaDefault = default(ArrayBuilder<int>);
        viaDefault.Add(7);
        Assert.Equal([7], viaDefault.ToArray());
    }

    [Fact]
    public void No_item_gives_the_shared_empty_array_and_never_a_new_one()
    {
        var builder = new ArrayBuilder<string>();
        Assert.Same(Array.Empty<string>(), builder.ToArray());
        var viaDefault = default(ArrayBuilder<string>);
        Assert.Same(Array.Empty<string>(), viaDefault.ToArray());
    }

    [Fact]
    public void Extra_room_is_left_after_the_items_and_is_default()
    {
        var builder = new ArrayBuilder<int>();
        for (var i = 1; i <= 40; i++) builder.Add(i);
        var result = builder.ToArray(3);
        Assert.Equal(43, result.Length);
        Assert.Equal(Enumerable.Range(1, 40), result.Take(40));
        Assert.All(result.Skip(40), x => Assert.Equal(0, x));
        var none = new ArrayBuilder<int>();
        Assert.Equal(2, none.ToArray(2).Length);
        var zero = new ArrayBuilder<int>();
        zero.Add(5);
        Assert.Equal([5], zero.ToArray(0));
    }

    [Fact]
    public void Dispose_can_be_repeated_and_follows_ToArray_and_leaves_an_empty_builder()
    {
        var builder = new ArrayBuilder<int>();
        builder.Add(1);
        builder.Add(2);
        Assert.Equal([1, 2], builder.ToArray());
        builder.Dispose();
        builder.Dispose();
        Assert.Same(Array.Empty<int>(), builder.ToArray());
        builder.Add(9);
        Assert.Equal([9], builder.ToArray());
    }

    [Fact]
    public void The_emitted_shape_with_a_finally_block_returns_the_buffer_when_the_loop_throws()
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
        Assert.Same(Array.Empty<int>(), builder.ToArray());
    }

    [Fact]
    public void The_pool_keeps_no_reference_after_disposal()
    {
        var builder = new ArrayBuilder<string>();
        for (var i = 0; i < 100; i++) builder.Add("item " + i);
        builder.Dispose();
        // The shared pool hands the same array back to this thread, if it hands back any of that size; either way no element of it may be a leftover item.
        var rented = ArrayPool<string>.Shared.Rent(128);
        try { Assert.All(rented, x => Assert.Null(x)); }
        finally { ArrayPool<string>.Shared.Return(rented, true); }
    }

    [Fact]
    public void Reference_and_value_tuple_items_are_kept_in_order()
    {
        var builder = new ArrayBuilder<(int, string)>();
        for (var i = 0; i < 70; i++) builder.Add((i, "v" + i));
        var result = builder.ToArray();
        Assert.Equal(70, result.Length);
        Assert.Equal((69, "v69"), result[69]);
        Assert.Equal((0, "v0"), result[0]);
    }
}
