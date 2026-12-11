static class GenericSelectWhere
{
    public static Scenario SelectWhereCount<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-select-where-count", Gate.Zero, () => a.Select(f).Where(p).Count());

    public static Scenario StringSelectWhereCount<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-string-select-where-count", Gate.Zero, () => a.Select(f).Where(p).Count());

    public static Scenario StringSelectWhereSum<T>(T[] a, Func<T, int> f, Func<int, bool> p) =>
        new("generic-string-select-where-sum", Gate.Zero, () => a.Select(f).Where(p).Sum());

    public static Scenario ListSelectWhereToList<T>(List<T> a, Func<T, int> f, Func<int, bool> p) =>
        new("generic-list-select-where-tolist", Gate.NoMore, Items: () => a.Select(f).Where(p).ToList(),
            Capacity: false);

    public static Scenario StringSelectWhereToList<T>(T[] a, Func<T, int> f, Func<int, bool> p) =>
        new("generic-string-select-where-tolist", Gate.NoMore, Items: () => a.Select(f).Where(p).ToList(),
            Capacity: false);
}
