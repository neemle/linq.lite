namespace Strict;

// Windows, conditions on the order and parts joined to a source.
internal static class Windows
{
    public static Shape[] All() =>
    [
        new(nameof(ArraySkipTakeSum), ArraySkipTakeSum),
        new(nameof(ListSkipTakeToList), ListSkipTakeToList),
        new(nameof(ArrayTakeCount), ArrayTakeCount),
        new(nameof(ArraySkipToArray), ArraySkipToArray),
        new(nameof(ArrayTakeRangeToArray), ArrayTakeRangeToArray),
        new(nameof(ListWhereTakeToList), ListWhereTakeToList),
        new(nameof(ListSkipSelectSum), ListSkipSelectSum),
        new(nameof(ArrayTakeWhileSum), ArrayTakeWhileSum),
        new(nameof(ArraySkipWhileCount), ArraySkipWhileCount),
        new(nameof(ArraySkipLastSum), ArraySkipLastSum),
        new(nameof(ListTakeLastSum), ListTakeLastSum),
        new(nameof(ArrayAppendSum), ArrayAppendSum),
        new(nameof(ListPrependToList), ListPrependToList),
        new(nameof(ArrayConcatCount), ArrayConcatCount),
        new(nameof(ListWhereConcatSum), ListWhereConcatSum),
        new(nameof(ArrayDefaultIfEmptySum), ArrayDefaultIfEmptySum),
    ];

    private static long ArraySkipTakeSum(Data d) => d.Ints.Skip(2).Take(50).Sum();

    private static long ListSkipTakeToList(Data d) => d.List.Skip(2).Take(50).ToList().Count;

    private static long ArrayTakeCount(Data d) => d.Ints.Take(50).Count();

    private static long ArraySkipToArray(Data d) => d.Ints.Skip(2).ToArray().Length;

    private static long ArrayTakeRangeToArray(Data d) => d.Ints.Take(1..^1).ToArray().Length;

    private static long ListWhereTakeToList(Data d) => d.List.Where(x => x % 3 != 0).Take(50).ToList().Count;

    private static long ListSkipSelectSum(Data d) => d.List.Skip(2).Select(x => x * 2).Sum();

    private static long ArrayTakeWhileSum(Data d) => d.Ints.TakeWhile(x => x >= 0).Sum();

    private static long ArraySkipWhileCount(Data d) => d.Ints.SkipWhile(x => x % 3 != 0).Count();

    private static long ArraySkipLastSum(Data d) => d.Ints.SkipLast(2).Sum();

    private static long ListTakeLastSum(Data d) => d.List.TakeLast(50).Sum();

    private static long ArrayAppendSum(Data d) => d.Ints.Append(7).Sum();

    private static long ListPrependToList(Data d) => d.List.Prepend(7).ToList().Count;

    private static long ArrayConcatCount(Data d) => d.Ints.Concat(d.Same).Count();

    private static long ListWhereConcatSum(Data d) => d.List.Where(x => x % 3 != 0).Concat(d.Same).Sum();

    private static long ArrayDefaultIfEmptySum(Data d) => d.Ints.DefaultIfEmpty(1).Sum();
}
