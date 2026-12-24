// Index overloads at generic call sites: held behind a Select, first, and where a Select composes nothing.
static class GenericIndexChains
{
    public static Scenario[] All(int[] data, List<int> list, string[] words) =>
    [
        HeldWhereCount("generic-select-indexed-where-count", data, x => x * 2, (x, i) => x > i),
        HeldWhereCount("generic-string-select-indexed-where-count", words, x => x, (x, i) => x.Length > i),
        IndexedSelectWhereSum(data, (x, i) => x + i, x => x > 6),
        IndexedSelectToList(list, (x, i) => x - i),
        SelectIndexedSelectSelectSum(data, x => x * 2, (x, i) => x + i, x => x + 1),
    ];

    private static Scenario HeldWhereCount<T>(string name, T[] a, Func<T, T> f, Func<T, int, bool> p) =>
        new(name, Gate.Zero, () => a.Select(f).Where(p).Count());

    private static Scenario IndexedSelectWhereSum<T>(T[] a, Func<T, int, int> f, Func<int, bool> p) =>
        new("generic-indexed-select-where-sum", Gate.Zero, () => a.Select(f).Where(p).Sum());

    private static Scenario IndexedSelectToList<T>(List<T> a, Func<T, int, int> f) =>
        new("generic-list-indexed-select-tolist", Gate.NoMore, Items: () => a.Select(f).ToList());

    private static Scenario SelectIndexedSelectSelectSum<T>(
        T[] a, Func<T, T> f, Func<T, int, T> y, Func<T, int> g) =>
        new("generic-select-indexed-select-select-sum", Gate.Zero, () => a.Select(f).Select(y).Select(g).Sum());
}
