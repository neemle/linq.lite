// Index overloads at generic call sites: an index Where held behind a Select, and an index Select as the first Select.
static class GenericIndexChains
{
    public static Scenario[] All(int[] data, List<int> list, string[] words) =>
    [
        HeldWhereCount(data, x => x * 2, (x, i) => x > i),
        HeldStringWhereCount(words, x => x, (x, i) => x.Length > i),
        IndexedSelectWhereSum(data, (x, i) => x + i, x => x > 6),
        IndexedSelectToList(list, (x, i) => x - i),
    ];

    private static Scenario HeldWhereCount<T>(T[] a, Func<T, T> f, Func<T, int, bool> p) =>
        new("generic-select-indexed-where-count", Gate.Zero, () => a.Select(f).Where(p).Count());

    private static Scenario HeldStringWhereCount<T>(T[] a, Func<T, T> f, Func<T, int, bool> p) =>
        new("generic-string-select-indexed-where-count", Gate.Zero, () => a.Select(f).Where(p).Count());

    private static Scenario IndexedSelectWhereSum<T>(T[] a, Func<T, int, int> f, Func<int, bool> p) =>
        new("generic-indexed-select-where-sum", Gate.Zero, () => a.Select(f).Where(p).Sum());

    private static Scenario IndexedSelectToList<T>(List<T> a, Func<T, int, int> f) =>
        new("generic-list-indexed-select-tolist", Gate.NoMore, Items: () => a.Select(f).ToList());
}
