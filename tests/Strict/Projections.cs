namespace Strict;

internal static class Projections
{
    public static Shape[] All() =>
    [
        new(nameof(ArraySelectSum), ArraySelectSum),
        new(nameof(ListSelectSum), ListSelectSum),
        new(nameof(ArraySelectCount), ArraySelectCount),
        new(nameof(ArraySelectToArray), ArraySelectToArray),
        new(nameof(ArraySelectToList), ArraySelectToList),
        new(nameof(ListSelectToArray), ListSelectToArray),
        new(nameof(ListSelectToList), ListSelectToList),
        new(nameof(RangeSelectToArray), RangeSelectToArray),
        new(nameof(EnumerableSelectSum), EnumerableSelectSum),
        new(nameof(ArraySelectFirstOrDefault), ArraySelectFirstOrDefault),
        new(nameof(ArraySelectElementAtOrDefault), ArraySelectElementAtOrDefault),
        new(nameof(ArraySelectMax), ArraySelectMax, 1),
        new(nameof(ArraySelectSelectSum), ArraySelectSelectSum),
        new(nameof(ArrayWhereSelectCount), ArrayWhereSelectCount),
        new(nameof(ArrayWhereSelectSum), ArrayWhereSelectSum),
        new(nameof(ListWhereSelectSum), ListWhereSelectSum),
        new(nameof(ItemWhereSelectSum), ItemWhereSelectSum),
        new(nameof(ArrayWhereSelectToArray), ArrayWhereSelectToArray),
        new(nameof(ListWhereSelectToList), ListWhereSelectToList),
        new(nameof(ArraySelectWhereCount), ArraySelectWhereCount),
        new(nameof(ArrayIndexedSelectSum), ArrayIndexedSelectSum),
        new(nameof(ArrayIndexCount), ArrayIndexCount),
    ];

    private static long ArraySelectSum(Data d) => d.Ints.Select(x => x * 2 + 1).Sum();

    private static long ListSelectSum(Data d) => d.List.Select(x => x * 2 + 1).Sum();

    private static long ArraySelectCount(Data d) => d.Ints.Select(x => x * 2 + 1).Count();

    private static long ArraySelectToArray(Data d) => d.Ints.Select(x => x * 2 + 1).ToArray().Length;

    private static long ArraySelectToList(Data d) => d.Ints.Select(x => x * 2 + 1).ToList().Count;

    private static long ListSelectToArray(Data d) => d.List.Select(x => x * 2 + 1).ToArray().Length;

    private static long ListSelectToList(Data d) => d.List.Select(x => x * 2 + 1).ToList().Count;

    private static long RangeSelectToArray(Data d) =>
        Enumerable.Range(0, d.Ints.Length).Select(x => x * 2 + 1).ToArray().Length;

    private static long EnumerableSelectSum(Data d) => d.Lazy.Select(x => x * 2 + 1).Sum();

    private static long ArraySelectFirstOrDefault(Data d) => d.Ints.Select(x => x * 2 + 1).FirstOrDefault();

    private static long ArraySelectElementAtOrDefault(Data d) => d.Ints.Select(x => x * 2 + 1).ElementAtOrDefault(5);

    private static long ArraySelectMax(Data d) => d.Ints.Select(x => x * 2 + 1).Max();

    private static long ArraySelectSelectSum(Data d) => d.Ints.Select(x => x + 1).Select(x => x * 3).Sum();

    private static long ArrayWhereSelectCount(Data d) => d.Ints.Where(x => x % 3 != 0).Select(x => x * 2).Count();

    private static long ArrayWhereSelectSum(Data d) => d.Ints.Where(x => x % 3 != 0).Select(x => x * 2).Sum();

    private static long ListWhereSelectSum(Data d) => d.List.Where(x => x % 3 != 0).Select(x => x * 2).Sum();

    private static long ItemWhereSelectSum(Data d) => d.Items.Where(i => i.Key > 4).Select(i => i.Value).Sum();

    private static long ArrayWhereSelectToArray(Data d) =>
        d.Ints.Where(x => x % 3 != 0).Select(x => x * 2).ToArray().Length;

    private static long ListWhereSelectToList(Data d) =>
        d.List.Where(x => x % 3 != 0).Select(x => x * 2).ToList().Count;

    private static long ArraySelectWhereCount(Data d) => d.Ints.Select(x => x * 2).Where(x => x % 3 != 0).Count();

    private static long ArrayIndexedSelectSum(Data d) => d.Ints.Select((x, i) => x + i).Sum();

    private static long ArrayIndexCount(Data d) => d.Ints.Index().Count();
}
