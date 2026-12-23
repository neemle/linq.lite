static class SourceLengthRows
{
    public static Scenario[] All() =>
    [
        .. ClosedIntArray(),
        .. ClosedStringArray(),
        .. ClosedIntList(),
        .. ClosedStringList(),
        .. GenericIntArray(Array.Empty<int>(), [7], x => x > 2, x => x * 2, x => x + 1),
        .. GenericStringArray(Array.Empty<string>(), ["ccc"], x => x.Length > 1, x => x),
        .. GenericIntList([], [7], x => x > 2, x => x * 2),
        .. GenericStringList([], ["ccc"], x => x.Length > 1, x => x),
    ];

    private static Scenario[] ClosedIntArray()
    {
        int[] none = [];
        int[] one = [7];
        return
        [
            new("array-int-where-count-n0", Gate.Zero, () => none.Where(x => x > 2).Count()),
            new("array-int-where-count-n1", Gate.Zero, () => one.Where(x => x > 2).Count()),
            new("array-int-select-count-n0", Gate.Zero, () => none.Select(x => x * 2).Count()),
            new("array-int-select-count-n1", Gate.Zero, () => one.Select(x => x * 2).Count()),
            new("array-int-select-sum-n0", Gate.Zero, () => none.Select(x => x * 2).Sum()),
            new("array-int-select-fod-n0", Gate.Zero, () => none.Select(x => x * 2).FirstOrDefault()),
            new("array-int-select-tolist-n0", Gate.NoMore, Items: () => none.Select(x => x * 2).ToList()),
            new("array-int-where-select-fod-n0", Gate.Zero, () => none.Where(x => x > 2).Select(x => x * 2)
                .FirstOrDefault()),
            new("array-int-where-contains-n0", Gate.Zero, () => none.Where(x => x > 2).Contains(7) ? 1 : 0),
            new("array-int-where-eaod-n0", Gate.Zero, () => none.Where(x => x > 2).ElementAtOrDefault(0)),
            new("array-int-where-sod-n0", Gate.Zero, () => none.Where(x => x > 2).SingleOrDefault()),
            new("array-int-where-select-lod-n0", Gate.Zero, () => none.Where(x => x > 2).Select(x => x * 2)
                .LastOrDefault()),
        ];
    }

    private static Scenario[] ClosedStringArray()
    {
        string[] none = [];
        string[] one = ["ccc"];
        return
        [
            new("array-string-where-count-n0", Gate.Zero, () => none.Where(x => x.Length > 1).Count()),
            new("array-string-where-count-n1", Gate.Zero, () => one.Where(x => x.Length > 1).Count()),
            new("array-string-select-count-n0", Gate.Zero, () => none.Select(x => x.Length).Count()),
            new("array-string-select-count-n1", Gate.Zero, () => one.Select(x => x.Length).Count()),
            new("array-string-where-select-count-n0", Gate.Zero, () => none.Where(x => x.Length > 1)
                .Select(x => x.Length).Count()),
            new("array-string-where-select-count-n1", Gate.Zero, () => one.Where(x => x.Length > 1)
                .Select(x => x.Length).Count()),
            new("array-string-where-toarray-n0", Gate.NoMore, Elements: () => none.Where(x => x.Length > 1).ToArray()),
        ];
    }

    private static Scenario[] ClosedIntList()
    {
        List<int> none = [];
        List<int> one = [7];
        return
        [
            new("list-int-where-count-n0", Gate.Zero, () => none.Where(x => x > 2).Count()),
            new("list-int-where-count-n1", Gate.Zero, () => one.Where(x => x > 2).Count()),
            new("list-int-select-count-n0", Gate.Zero, () => none.Select(x => x * 2).Count()),
            new("list-int-select-count-n1", Gate.Zero, () => one.Select(x => x * 2).Count()),
            new("list-int-where-select-count-n0", Gate.Zero, () => none.Where(x => x > 2).Select(x => x * 2).Count()),
            new("list-int-where-select-count-n1", Gate.Zero, () => one.Where(x => x > 2).Select(x => x * 2).Count()),
            new("list-int-where-contains-n0", Gate.Zero, () => none.Where(x => x > 2).Contains(7) ? 1 : 0),
            new("list-int-where-eaod-n0", Gate.Zero, () => none.Where(x => x > 2).ElementAtOrDefault(0)),
            new("list-int-where-sod-n0", Gate.Zero, () => none.Where(x => x > 2).SingleOrDefault()),
            new("list-int-where-select-lod-n0", Gate.Zero, () => none.Where(x => x > 2).Select(x => x * 2)
                .LastOrDefault()),
        ];
    }

    private static Scenario[] ClosedStringList()
    {
        List<string> none = [];
        List<string> one = ["ccc"];
        return
        [
            new("list-string-where-count-n0", Gate.Zero, () => none.Where(x => x.Length > 1).Count()),
            new("list-string-where-count-n1", Gate.Zero, () => one.Where(x => x.Length > 1).Count()),
            new("list-string-select-count-n0", Gate.Zero, () => none.Select(x => x.Length).Count()),
            new("list-string-select-count-n1", Gate.Zero, () => one.Select(x => x.Length).Count()),
            new("list-string-where-select-count-n0", Gate.Zero, () => none.Where(x => x.Length > 1)
                .Select(x => x.Length).Count()),
            new("list-string-where-select-count-n1", Gate.Zero, () => one.Where(x => x.Length > 1)
                .Select(x => x.Length).Count()),
        ];
    }

    private static Scenario[] GenericIntArray<T>(T[] none, T[] one, Func<T, bool> p, Func<T, T> f, Func<T, int> n) =>
    [
        new("array-generic-int-where-count-n0", Gate.Zero, () => none.Where(p).Count()),
        new("array-generic-int-where-count-n1", Gate.Zero, () => one.Where(p).Count()),
        new("array-generic-int-select-count-n0", Gate.Zero, () => none.Select(f).Count()),
        new("array-generic-int-select-count-n1", Gate.Zero, () => one.Select(f).Count()),
        new("array-generic-int-where-select-count-n0", Gate.Zero, () => none.Where(p).Select(f).Count()),
        new("array-generic-int-where-select-count-n1", Gate.Zero, () => one.Where(p).Select(f).Count()),
        new("array-generic-int-select-where-count-n0", Gate.Zero, () => none.Select(f).Where(p).Count()),
        new("array-generic-int-select-where-count-n1", Gate.Zero, () => one.Select(f).Where(p).Count()),
        new("array-generic-int-select-any-n0", Gate.Zero, () => none.Select(n).Any() ? 1 : 0),
        new("array-generic-int-select-fod-n0", Gate.Zero, () => none.Select(n).FirstOrDefault()),
        new("array-generic-int-select-sum-n0", Gate.Zero, () => none.Select(n).Sum()),
        new("array-generic-int-select-tolist-n0", Gate.NoMore, Items: () => none.Select(n).ToList()),
        new("array-generic-int-where-select-any-n0", Gate.Zero, () => none.Where(p).Select(n).Any() ? 1 : 0),
    ];

    private static Scenario[] GenericStringArray<T>(T[] none, T[] one, Func<T, bool> p, Func<T, T> f) =>
    [
        new("array-generic-string-where-count-n0", Gate.Zero, () => none.Where(p).Count()),
        new("array-generic-string-where-count-n1", Gate.Zero, () => one.Where(p).Count()),
        new("array-generic-string-select-count-n0", Gate.Zero, () => none.Select(f).Count()),
        new("array-generic-string-select-count-n1", Gate.Zero, () => one.Select(f).Count()),
        new("array-generic-string-where-select-count-n0", Gate.Zero, () => none.Where(p).Select(f).Count()),
        new("array-generic-string-where-select-count-n1", Gate.Zero, () => one.Where(p).Select(f).Count()),
        new("array-generic-string-select-where-count-n0", Gate.Zero, () => none.Select(f).Where(p).Count()),
        new("array-generic-string-select-where-count-n1", Gate.Zero, () => one.Select(f).Where(p).Count()),
    ];

    private static Scenario[] GenericIntList<T>(List<T> none, List<T> one, Func<T, bool> p, Func<T, T> f) =>
    [
        new("list-generic-int-where-count-n0", Gate.Zero, () => none.Where(p).Count()),
        new("list-generic-int-where-count-n1", Gate.Zero, () => one.Where(p).Count()),
        new("list-generic-int-select-count-n0", Gate.Zero, () => none.Select(f).Count()),
        new("list-generic-int-select-count-n1", Gate.Zero, () => one.Select(f).Count()),
        new("list-generic-int-where-select-count-n0", Gate.Zero, () => none.Where(p).Select(f).Count()),
        new("list-generic-int-where-select-count-n1", Gate.Zero, () => one.Where(p).Select(f).Count()),
    ];

    private static Scenario[] GenericStringList<T>(List<T> none, List<T> one, Func<T, bool> p, Func<T, T> f) =>
    [
        new("list-generic-string-where-count-n0", Gate.Zero, () => none.Where(p).Count()),
        new("list-generic-string-where-count-n1", Gate.Zero, () => one.Where(p).Count()),
        new("list-generic-string-select-count-n0", Gate.Zero, () => none.Select(f).Count()),
        new("list-generic-string-select-count-n1", Gate.Zero, () => one.Select(f).Count()),
        new("list-generic-string-where-select-count-n0", Gate.Zero, () => none.Where(p).Select(f).Count()),
        new("list-generic-string-where-select-count-n1", Gate.Zero, () => one.Where(p).Select(f).Count()),
    ];
}
