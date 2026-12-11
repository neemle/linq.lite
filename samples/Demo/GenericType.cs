sealed class GenericType<T>(List<T> list)
{
    public static Scenario SelectSum(T[] a, Func<T, int> f) =>
        new("generic-type-select-sum", Gate.Zero, () => a.Select(f).Sum());

    public static Scenario WhereCount(T[] a, Func<T, bool> p) =>
        new("generic-type-string-where-count", Gate.Zero, () => a.Where(p).Count());

    public Scenario WhereSelectSum(Func<T, bool> p, Func<T, int> f) =>
        new("generic-type-list-where-select-sum", Gate.Zero, () => list.Where(p).Select(f).Sum());

    public Scenario SelectToList(Func<T, int> f) =>
        new("generic-type-string-list-select-tolist", Gate.NoMore, Items: () => list.Select(f).ToList(),
            Capacity: false);
}
