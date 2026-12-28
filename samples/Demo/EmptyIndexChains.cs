// Index overloads over an empty array: every adjacent pair of links with an index form, a terminal per answer form.
static class EmptyIndexChains
{
    public static Scenario[] All(int[] none) =>
    [
        .. Opaque(none),
        .. Selected(none),
        .. Filtered(none),
        GenericWhere(none, (x, i) => x > i),
        GenericWhereSelect(none, (x, i) => x > i, x => x + 1),
    ];

    private static Scenario[] Opaque(int[] none) =>
    [
        new("empty-indexed-where-count", Gate.Zero, () => none.Where((x, i) => x > i).Count()),
        new("empty-indexed-select-sum", Gate.Zero, () => none.Select((x, i) => x * i).Sum()),
        new("empty-indexed-where-indexed-where-any", Gate.Zero, () => none.Where((x, i) => x > i)
            .Where((x, i) => i > 0).Any() ? 1 : 0),
        new("empty-indexed-where-indexed-select-all", Gate.Zero, () => none.Where((x, i) => x > i)
            .Select((x, i) => x + i).All(x => x > 0) ? 1 : 0),
        new("empty-indexed-select-indexed-where-fod", Gate.Zero, () => none.Select((x, i) => x + i)
            .Where((x, i) => x > i).FirstOrDefault()),
        new("empty-indexed-select-indexed-select-lod", Gate.Zero, () => none.Select((x, i) => x + i)
            .Select((x, i) => x * i).LastOrDefault()),
        new("empty-where-indexed-where-sod", Gate.Zero, () => none.Where(x => x > 0).Where((x, i) => i > 0)
            .SingleOrDefault()),
        new("empty-where-indexed-select-contains", Gate.Zero, () => none.Where(x => x > 0).Select((x, i) => x + i)
            .Contains(1) ? 1 : 0),
        new("empty-select-indexed-where-eaod", Gate.Zero, () => none.Select(x => x + 1).Where((x, i) => i > 0)
            .ElementAtOrDefault(1)),
        new("empty-select-indexed-select-tolist", Gate.NoMore, Items: () => none.Select(x => x + 1)
            .Select((x, i) => x + i).ToList()),
        new("empty-indexed-where-toarray", Gate.NoMore, Elements: () => none.Where((x, i) => x > i).ToArray()),
    ];

    private static Scenario[] Selected(int[] none) =>
    [
        new("empty-indexed-where-select-count", Gate.Zero, () => none.Where((x, i) => x > i).Select(x => x + 1)
            .Count()),
        new("empty-indexed-select-select-sum", Gate.Zero, () => none.Select((x, i) => x + i).Select(x => x * 2)
            .Sum()),
        new("empty-indexed-where-select-any", Gate.Zero, () => none.Where((x, i) => x > i).Select(x => x + 1)
            .Any() ? 1 : 0),
        new("empty-indexed-select-select-all", Gate.Zero, () => none.Select((x, i) => x + i).Select(x => x * 2)
            .All(x => x > 0) ? 1 : 0),
        new("empty-indexed-where-select-fod", Gate.Zero, () => none.Where((x, i) => x > i).Select(x => x + 1)
            .FirstOrDefault()),
        new("empty-indexed-select-select-lod", Gate.Zero, () => none.Select((x, i) => x + i).Select(x => x * 2)
            .LastOrDefault()),
        new("empty-indexed-where-select-sod", Gate.Zero, () => none.Where((x, i) => x > i).Select(x => x + 1)
            .SingleOrDefault()),
        new("empty-indexed-select-select-contains", Gate.Zero, () => none.Select((x, i) => x + i).Select(x => x * 2)
            .Contains(1) ? 1 : 0),
        new("empty-indexed-where-select-eaod", Gate.Zero, () => none.Where((x, i) => x > i).Select(x => x + 1)
            .ElementAtOrDefault(1)),
        new("empty-indexed-select-select-tolist", Gate.NoMore, Items: () => none.Select((x, i) => x + i)
            .Select(x => x * 2).ToList()),
        new("empty-indexed-where-select-toarray", Gate.NoMore, Elements: () => none.Where((x, i) => x > i)
            .Select(x => x + 1).ToArray()),
    ];

    private static Scenario[] Filtered(int[] none) =>
    [
        new("empty-indexed-where-where-aggregate-seed", Gate.Zero, () => none.Where((x, i) => x > i)
            .Where(x => x > 2).Aggregate(100, (t, x) => t * 31 + x)),
        new("empty-indexed-select-where-aggregate-selector", Gate.Zero, () => none.Select((x, i) => x + i)
            .Where(x => x > 2).Aggregate(100, (t, x) => t * 31 + x, t => t + 1)),
        new("empty-indexed-where-select-indexed-where-count", Gate.Zero, () => none.Where((x, i) => x > i)
            .Select(x => x + 1).Where((x, i) => i > 0).Count()),
    ];

    private static Scenario GenericWhere<T>(T[] a, Func<T, int, bool> p) =>
        new("generic-empty-indexed-where-count", Gate.Zero, () => a.Where(p).Count());

    private static Scenario GenericWhereSelect<T>(T[] a, Func<T, int, bool> p, Func<T, T> f) =>
        new("generic-empty-indexed-where-select-count", Gate.Zero, () => a.Where(p).Select(f).Count());
}
