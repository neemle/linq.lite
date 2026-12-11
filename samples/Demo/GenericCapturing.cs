static class GenericCapturing
{
    public static Scenario SelectToList<T>(T[] a, int bias, Func<T, int> f) =>
        new("generic-capture-string-select-tolist", Gate.NoMore, Items: () => a.Select(x => f(x) + bias).ToList(),
            Capacity: false);

    public static Scenario WhereCount<T>(T[] a, Func<T, int> f) =>
        new("generic-capture-where-count", Gate.NoMore, () => { var m = 5; return a.Where(x => f(x) > m).Count(); });

    public static Scenario ListSelectSum<T>(List<T> a, int bias, Func<T, int> f) =>
        new("generic-capture-list-select-sum", Gate.NoMore, () => a.Select(x => f(x) + bias).Sum());
}
