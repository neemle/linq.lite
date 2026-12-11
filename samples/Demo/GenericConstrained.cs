static class GenericConstrained
{
    public static Scenario StructSelectSum<T>(T[] a, Func<T, int> f) where T : struct =>
        new("generic-struct-select-sum", Gate.Zero, () => a.Select(f).Sum());

    public static Scenario StructWhereSelectToList<T>(List<T> a, Func<T, bool> p, Func<T, int> f) where T : struct =>
        new("generic-struct-list-where-select-tolist", Gate.NoMore, Items: () => a.Where(p).Select(f).ToList(),
            Capacity: false);

    public static Scenario ComparableWhereCount<T>(T[] a) where T : IComparable<T> =>
        new("generic-comparable-where-count", Gate.Zero, () => a.Where(x => Sign(x) > 0).Count());

    public static Scenario ComparableSelectSum<T>(T[] a) where T : IComparable<T> =>
        new("generic-comparable-string-select-sum", Gate.Zero, () => a.Select(x => Sign(x)).Sum());

    static int Sign<T>(T x) where T : IComparable<T> => x.CompareTo(default!);
}
