using System.Runtime.CompilerServices;

namespace InlineSpike;

// The same text in every variant; the build decides who runs it: System.Linq, the delegate, or the inlined body.
internal static class Rows
{
    public static Func<Data, long> Of(string row) => row switch
    {
        "array-where-count" => ArrayWhereCount,
        "array-select-sum" => ArraySelectSum,
        "array-where-select-sum" => ArrayWhereSelectSum,
        "array-select-toarray" => ArraySelectToArray,
        "array-where-select-toarray" => ArrayWhereSelectToArray,
        "list-where-count" => ListWhereCount,
        "list-where-select-sum" => ListWhereSelectSum,
        "list-select-tolist" => ListSelectToList,
        "class-where-select-sum" => ClassWhereSelectSum,
        _ => throw new ArgumentException(row, nameof(row)),
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArrayWhereCount(Data data) => data.Numbers.Where(x => x % 3 != 0).Count();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArraySelectSum(Data data) => data.Numbers.Select(x => x * 2 + 1).Sum();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArrayWhereSelectSum(Data data) =>
        data.Numbers.Where(x => x % 3 != 0).Select(x => x * 2 + 1).Sum();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArraySelectToArray(Data data) => data.Numbers.Select(x => x * 2 + 1).ToArray().Length;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ArrayWhereSelectToArray(Data data) =>
        data.Numbers.Where(x => x % 3 != 0).Select(x => x * 2 + 1).ToArray().Length;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ListWhereCount(Data data) => data.Listed.Where(x => x % 3 != 0).Count();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ListWhereSelectSum(Data data) =>
        data.Listed.Where(x => x % 3 != 0).Select(x => x * 2 + 1).Sum();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ListSelectToList(Data data) => data.Listed.Select(x => x * 2 + 1).ToList().Count;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long ClassWhereSelectSum(Data data) =>
        data.Items.Where(item => item.Key > 4).Select(item => item.Value).Sum();
}
