namespace Strict;

// Each chain is written in the method that names its shape; the tool reads the generator's report by that line.
internal static class Filters
{
    public static Shape[] All() =>
    [
        new(nameof(ArrayWhereCount), ArrayWhereCount),
        new(nameof(ListWhereCount), ListWhereCount),
        new(nameof(ListWhereLongCount), ListWhereLongCount),
        new(nameof(ArrayWhereSum), ArrayWhereSum),
        new(nameof(ListWhereSum), ListWhereSum),
        new(nameof(ArrayWhereWhereCount), ArrayWhereWhereCount),
        new(nameof(StringWhereCount), StringWhereCount),
        new(nameof(ItemWhereCount), ItemWhereCount),
        new(nameof(NullableWhereCount), NullableWhereCount),
        new(nameof(LargeWhereCount), LargeWhereCount),
        new(nameof(EnumerableWhereCount), EnumerableWhereCount),
        new(nameof(CollectionWhereCount), CollectionWhereCount),
        new(nameof(RangeWhereCount), RangeWhereCount),
        new(nameof(ArrayWhereAny), ArrayWhereAny),
        new(nameof(ListWhereFirstOrDefault), ListWhereFirstOrDefault),
        new(nameof(ArrayWhereLastOrDefault), ArrayWhereLastOrDefault),
        new(nameof(ArrayWhereToArray), ArrayWhereToArray),
        new(nameof(ListWhereToList), ListWhereToList),
        new(nameof(ItemWhereToList), ItemWhereToList),
        new(nameof(ArrayIndexedWhereCount), ArrayIndexedWhereCount),
        new(nameof(ArrayOfTypeCount), ArrayOfTypeCount),
        new(nameof(ArrayCastSum), ArrayCastSum),
    ];

    private static long ArrayWhereCount(Data d) => d.Ints.Where(x => x % 3 != 0).Count();

    private static long ListWhereCount(Data d) => d.List.Where(x => x % 3 != 0).Count();

    private static long ListWhereLongCount(Data d) => d.List.Where(x => x % 3 != 0).LongCount();

    private static long ArrayWhereSum(Data d) => d.Ints.Where(x => x % 3 != 0).Sum();

    private static long ListWhereSum(Data d) => d.List.Where(x => x % 3 != 0).Sum();

    private static long ArrayWhereWhereCount(Data d) => d.Ints.Where(x => x % 3 != 0).Where(x => x % 2 == 0).Count();

    private static long StringWhereCount(Data d) => d.Strings.Where(s => s.Length > 1).Count();

    private static long ItemWhereCount(Data d) => d.Items.Where(i => i.Key > 4).Count();

    private static long NullableWhereCount(Data d) => d.Nullables.Where(x => x.HasValue).Count();

    private static long LargeWhereCount(Data d) => d.Larges.Where(x => x.A % 3 != 0).Count();

    private static long EnumerableWhereCount(Data d) => d.Lazy.Where(x => x % 3 != 0).Count();

    private static long CollectionWhereCount(Data d) => d.Set.Where(x => x % 3 != 0).Count();

    private static long RangeWhereCount(Data d) => Enumerable.Range(0, d.Ints.Length).Where(x => x % 3 != 0).Count();

    private static long ArrayWhereAny(Data d) => d.Ints.Where(x => x < 0).Any() ? 1 : 0;

    private static long ListWhereFirstOrDefault(Data d) => d.List.Where(x => x % 3 != 0).FirstOrDefault();

    private static long ArrayWhereLastOrDefault(Data d) => d.Ints.Where(x => x % 3 != 0).LastOrDefault();

    private static long ArrayWhereToArray(Data d) => d.Ints.Where(x => x % 3 != 0).ToArray().Length;

    private static long ListWhereToList(Data d) => d.List.Where(x => x % 3 != 0).ToList().Count;

    private static long ItemWhereToList(Data d) => d.ItemList.Where(i => i.Key > 4).ToList().Count;

    private static long ArrayIndexedWhereCount(Data d) => d.Ints.Where((x, i) => x > i).Count();

    private static long ArrayOfTypeCount(Data d) => d.Nullables.OfType<int>().Count();

    private static long ArrayCastSum(Data d) => d.Nullables.Cast<int?>().Sum() ?? 0;
}
