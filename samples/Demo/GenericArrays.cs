static class GenericArrays
{
    public static Scenario SelectToArray<T>(T[] a, Func<T, T> f) =>
        new("generic-select-toarray", Gate.NoMore, Elements: () => a.Select(f).ToArray());

    public static Scenario WhereToArray<T>(T[] a, Func<T, bool> p) =>
        new("generic-where-toarray", Gate.NoMore, Elements: () => a.Where(p).ToArray());

    public static Scenario WhereSelectToArray<T>(T[] a, Func<T, bool> p, Func<T, T> f) =>
        new("generic-where-select-toarray", Gate.NoMore, Elements: () => a.Where(p).Select(f).ToArray());

    public static Scenario SelectWhereToArray<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-select-where-toarray", Gate.NoMore, Elements: () => a.Select(f).Where(p).ToArray());

    public static Scenario SelectSelectToArray<T>(T[] a, Func<T, T> f) =>
        new("generic-select-select-toarray", Gate.NoMore, Elements: () => a.Select(f).Select(f).ToArray());

    public static Scenario WhereSelectSelectToArray<T>(T[] a, Func<T, bool> p, Func<T, T> f) =>
        new("generic-wss-toarray", Gate.NoMore, Elements: () => a.Where(p).Select(f).Select(f).ToArray());

    public static Scenario SelectWhereSelectWhereToArray<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-swsw-toarray", Gate.NoMore, Elements: () => a.Select(f).Where(p).Select(f).Where(p).ToArray());

    public static Scenario StringSelectToArray<T>(T[] a, Func<T, int> f) =>
        new("generic-string-select-toarray", Gate.NoMore, Elements: () => a.Select(f).ToArray());

    public static Scenario StringWhereSelectToArray<T>(T[] a, Func<T, bool> p, Func<T, int> f) =>
        new("generic-string-where-select-toarray", Gate.NoMore, Elements: () => a.Where(p).Select(f).ToArray());

    public static Scenario ListSelectToArray<T>(List<T> a, Func<T, T> f) =>
        new("generic-list-select-toarray", Gate.NoMore, Elements: () => a.Select(f).ToArray());

    public static Scenario ListWhereToArray<T>(List<T> a, Func<T, bool> p) =>
        new("generic-list-where-toarray", Gate.NoMore, Elements: () => a.Where(p).ToArray());

    public static Scenario ListWhereSelectToArray<T>(List<T> a, Func<T, bool> p, Func<T, T> f) =>
        new("generic-list-where-select-toarray", Gate.NoMore, Elements: () => a.Where(p).Select(f).ToArray());

    public static Scenario EmptySelectToArray<T>(T[] a, Func<T, T> f) =>
        new("generic-empty-select-toarray", Gate.NoMore, Elements: () => a.Select(f).ToArray());

    public static Scenario EmptyWhereToArray<T>(T[] a, Func<T, bool> p) =>
        new("generic-empty-where-toarray", Gate.NoMore, Elements: () => a.Where(p).ToArray());

    public static Scenario EmptySelectWhereToArray<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-empty-select-where-toarray", Gate.NoMore, Elements: () => a.Select(f).Where(p).ToArray());

    public static Scenario EmptySelectSelectToArray<T>(T[] a, Func<T, T> f) =>
        new("generic-empty-select-select-toarray", Gate.NoMore, Elements: () => a.Select(f).Select(f).ToArray());

    public static Scenario EmptyWhereSelectSelectToArray<T>(T[] a, Func<T, bool> p, Func<T, T> f) =>
        new("generic-empty-wss-toarray", Gate.NoMore, Elements: () => a.Where(p).Select(f).Select(f).ToArray());

    public static Scenario EmptyListWhereSelectToArray<T>(List<T> a, Func<T, bool> p, Func<T, T> f) =>
        new("generic-empty-list-ws-toarray", Gate.NoMore, Elements: () => a.Where(p).Select(f).ToArray());
}
