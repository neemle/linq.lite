static class GenericMatches
{
    public static Scenario FirstpWhere<T>(T[] a, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-firstp-where", Gate.Zero, () => a.Where(p).First(q) is int v ? v : -1);

    public static Scenario FirstpSelect<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-firstp-select", Gate.Zero, () => a.Select(f).First(q) is int v ? v : -1);

    public static Scenario FirstpPushed<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-firstp-select-where", Gate.Zero, () => a.Select(f).Where(p).First(q) is int v ? v : -1);

    public static Scenario FodpWhere<T>(T[] a, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-fodp-where", Gate.Zero, () => a.Where(p).FirstOrDefault(q) is int v ? v : -1);

    public static Scenario FodpSelect<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-fodp-select", Gate.Zero, () => a.Select(f).FirstOrDefault(q) is int v ? v : -1);

    public static Scenario FodpPushed<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-fodp-select-where", Gate.Zero, () => a.Select(f).Where(p).FirstOrDefault(q) is int v ? v : -1);

    public static Scenario LastpWhere<T>(T[] a, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-lastp-where", Gate.Zero, () => a.Where(p).Last(q) is int v ? v : -1);

    public static Scenario LastpSelect<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-lastp-select", Gate.Zero, () => a.Select(f).Last(q) is int v ? v : -1);

    public static Scenario LastpPushed<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-lastp-select-where", Gate.Zero, () => a.Select(f).Where(p).Last(q) is int v ? v : -1);

    public static Scenario LodpWhere<T>(T[] a, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-lodp-where", Gate.Zero, () => a.Where(p).LastOrDefault(q) is int v ? v : -1);

    public static Scenario LodpSelect<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-lodp-select", Gate.Zero, () => a.Select(f).LastOrDefault(q) is int v ? v : -1);

    public static Scenario LodpPushed<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-lodp-select-where", Gate.Zero, () => a.Select(f).Where(p).LastOrDefault(q) is int v ? v : -1);

    public static Scenario SingleWhere<T>(T[] a, Func<T, bool> p) =>
        new("generic-single-where", Gate.Zero, () => a.Where(p).Single() is int v ? v : -1);

    public static Scenario SingleSelect<T>(T[] a, Func<T, T> f) =>
        new("generic-single-select", Gate.Zero, () => a.Select(f).Single() is int v ? v : -1);

    public static Scenario SinglePushed<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-single-select-where", Gate.Zero, () => a.Select(f).Where(p).Single() is int v ? v : -1);

    public static Scenario SodWhere<T>(T[] a, Func<T, bool> p) =>
        new("generic-sod-where", Gate.Zero, () => a.Where(p).SingleOrDefault() is int v ? v : -1);

    public static Scenario SodSelect<T>(T[] a, Func<T, T> f) =>
        new("generic-sod-select", Gate.Zero, () => a.Select(f).SingleOrDefault() is int v ? v : -1);

    public static Scenario SodPushed<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-sod-select-where", Gate.Zero, () => a.Select(f).Where(p).SingleOrDefault() is int v ? v : -1);

    public static Scenario SinglepWhere<T>(T[] a, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-singlep-where", Gate.Zero, () => a.Where(p).Single(q) is int v ? v : -1);

    public static Scenario SinglepSelect<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-singlep-select", Gate.Zero, () => a.Select(f).Single(q) is int v ? v : -1);

    public static Scenario SinglepPushed<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-singlep-select-where", Gate.Zero, () => a.Select(f).Where(p).Single(q) is int v ? v : -1);

    public static Scenario SodpWhere<T>(T[] a, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-sodp-where", Gate.Zero, () => a.Where(p).SingleOrDefault(q) is int v ? v : -1);

    public static Scenario SodpSelect<T>(T[] a, Func<T, T> f, Func<T, bool> q) =>
        new("generic-sodp-select", Gate.Zero, () => a.Select(f).SingleOrDefault(q) is int v ? v : -1);

    public static Scenario SodpPushed<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, bool> q) =>
        new("generic-sodp-select-where", Gate.Zero, () => a.Select(f).Where(p).SingleOrDefault(q) is int v ? v : -1);
}
