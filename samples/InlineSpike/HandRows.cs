using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace InlineSpike;

// The floor: the loop a person would write, with no frame around it. Inlined minus hand is the frame of a site.
internal static class HandRows
{
    public static Func<Data, long> Of(string row) => row switch
    {
        "array-where-count" => ArrayWhereCount,
        "array-select-sum" => ArraySelectSum,
        "array-where-select-sum" => ArrayWhereSelectSum,
        "array-select-toarray" => ArraySelectToArray,
        "list-where-count" => ListWhereCount,
        "list-where-select-sum" => ListWhereSelectSum,
        "class-where-select-sum" => ClassWhereSelectSum,
        "array-where-count-body" => ArrayWhereCountBody,
        "array-where-count-kernel" => ArrayWhereCountKernel,
        "list-where-count-body" => ListWhereCountBody,
        "list-where-count-kernel" => ListWhereCountKernel,
        "list-where-count-readonly" => ListWhereCountReadOnly,
        _ => throw new ArgumentException(row, nameof(row)),
    };

    private static readonly Func<int, bool> Kept = static x => x % 3 != 0;

    // The generated frame by hand: the delegate in a local, the loop in the method that holds the rest.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArrayWhereCountBody(Data data)
    {
        var items = data.Numbers;
        var kept = Kept;
        var count = 0;
        for (var position = 0; position < items.Length; position = unchecked(position + 1))
        {
            if (!kept(items[position]))
            {
                continue;
            }

            count = checked(count + 1);
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ListWhereCountBody(Data data)
    {
        var items = CollectionsMarshal.AsSpan(data.Listed);
        var kept = Kept;
        var count = 0;
        for (var position = 0; position < items.Length; position = unchecked(position + 1))
        {
            if (!kept(items[position]))
            {
                continue;
            }

            count = checked(count + 1);
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ListWhereCountReadOnly(Data data)
    {
        ReadOnlySpan<int> items = CollectionsMarshal.AsSpan(data.Listed);
        var kept = Kept;
        var count = 0;
        for (var position = 0; position < items.Length; position = unchecked(position + 1))
        {
            if (!kept(items[position]))
            {
                continue;
            }

            count = checked(count + 1);
        }

        return count;
    }

    // The candidate fix by hand: System.Linq's shape, the loop in a method that takes the span and the delegate.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArrayWhereCountKernel(Data data) => Counted(data.Numbers, Kept);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ListWhereCountKernel(Data data) => Counted(CollectionsMarshal.AsSpan(data.Listed), Kept);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Counted(ReadOnlySpan<int> items, Func<int, bool> kept)
    {
        var count = 0;
        foreach (var item in items)
        {
            if (kept(item))
            {
                count = checked(count + 1);
            }
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArrayWhereCount(Data data)
    {
        var count = 0;
        foreach (var x in data.Numbers)
        {
            if (x % 3 != 0)
            {
                count++;
            }
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArraySelectSum(Data data)
    {
        var sum = 0;
        foreach (var x in data.Numbers)
        {
            sum = checked(sum + (x * 2 + 1));
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArrayWhereSelectSum(Data data)
    {
        var sum = 0;
        foreach (var x in data.Numbers)
        {
            if (x % 3 != 0)
            {
                sum = checked(sum + (x * 2 + 1));
            }
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArraySelectToArray(Data data)
    {
        var source = data.Numbers;
        var made = new int[source.Length];
        for (var at = 0; at < made.Length; at++)
        {
            made[at] = source[at] * 2 + 1;
        }

        return made.Length;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ListWhereCount(Data data)
    {
        var count = 0;
        foreach (var x in CollectionsMarshal.AsSpan(data.Listed))
        {
            if (x % 3 != 0)
            {
                count++;
            }
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ListWhereSelectSum(Data data)
    {
        var sum = 0;
        foreach (var x in CollectionsMarshal.AsSpan(data.Listed))
        {
            if (x % 3 != 0)
            {
                sum = checked(sum + (x * 2 + 1));
            }
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ClassWhereSelectSum(Data data)
    {
        var sum = 0;
        foreach (var item in data.Items)
        {
            if (item.Key > 4)
            {
                sum = checked(sum + item.Value);
            }
        }

        return sum;
    }
}
