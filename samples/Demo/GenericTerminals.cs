static class GenericTerminals
{
    public static Scenario WhereCount<T>(T[] a, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-where-countp", Gate.Zero, () => a.Where(p).Count(q));

    public static Scenario SelectAny<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-select-any", Gate.Zero, () => a.Select(f).Any(q) ? 1 : 0);

    public static Scenario SelectAll<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-select-all", Gate.Zero, () => a.Select(f).All(q) ? 1 : 0);

    public static Scenario WhereSelectCount<T>(T[] a, Func<T, bool> p, Func<T, T> f, Func<T, bool> q) =>
        new("generic-where-select-countp", Gate.Zero, () => a.Where(p).Select(f).Count(q));

    public static Scenario WhereSelectAny<T>(T[] a, Func<T, bool> p, Func<T, T> f, Func<T, bool> q) =>
        new("generic-where-select-any", Gate.Zero, () => a.Where(p).Select(f).Any(q) ? 1 : 0);

    public static Scenario WhereSelectAll<T>(T[] a, Func<T, bool> p, Func<T, T> f, Func<T, bool> q) =>
        new("generic-where-select-all", Gate.Zero, () => a.Where(p).Select(f).All(q) ? 1 : 0);

    public static Scenario SelectSelectCount<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-select-select-countp", Gate.Zero, () => a.Select(f).Select(f).Count(q));

    public static Scenario SelectSelectAny<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-select-select-any", Gate.Zero, () => a.Select(f).Select(f).Any(q) ? 1 : 0);

    public static Scenario SelectSelectAll<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-select-select-all", Gate.Zero, () => a.Select(f).Select(f).All(q) ? 1 : 0);

    public static Scenario SelectWhereCount<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-select-where-countp", Gate.Zero, () => a.Select(f).Where(p).Count(q));

    public static Scenario SelectWhereAny<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-select-where-any", Gate.Zero, () => a.Select(f).Where(p).Any(q) ? 1 : 0);

    public static Scenario SelectWhereAll<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-select-where-all", Gate.Zero, () => a.Select(f).Where(p).All(q) ? 1 : 0);

    public static Scenario ListWhereSelectCount<T>(List<T> a, Func<T, bool> p, Func<T, T> f, Func<T, bool> q) =>
        new("generic-list-where-select-countp", Gate.Zero, () => a.Where(p).Select(f).Count(q));

    public static Scenario ListSelectSelectAny<T>(List<T> a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-list-select-select-any", Gate.Zero, () => a.Select(f).Select(f).Any(q) ? 1 : 0);

    public static Scenario ListSelectWhereAll<T>(List<T> a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-list-select-where-all", Gate.Zero, () => a.Select(f).Where(p).All(q) ? 1 : 0);

    public static Scenario ListWhereAny<T>(List<T> a, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-list-where-any", Gate.Zero, () => a.Where(p).Any(q) ? 1 : 0);

    public static Scenario StringWhereSelectCount<T>(T[] a, Func<T, bool> p, Func<T, T> f, Func<T, bool> q) =>
        new("generic-string-where-select-countp", Gate.Zero, () => a.Where(p).Select(f).Count(q));
}
