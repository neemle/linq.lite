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
        _ => throw new ArgumentException(row, nameof(row)),
    };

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
