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

    public static Scenario AnyWhere<T>(T[] a, Func<T, bool> p) =>
        new("generic-any-where", Gate.Zero, () => a.Where(p).Any() ? 1 : 0);

    public static Scenario AnySelect<T>(T[] a, Func<T, T> f) =>
        new("generic-any-select", Gate.Zero, () => a.Select(f).Any() ? 1 : 0);

    public static Scenario AnyWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, T> f) =>
        new("generic-any-where-select", Gate.Zero, () => a.Where(p).Select(f).Any() ? 1 : 0);

    public static Scenario AnySelectSelect<T>(T[] a, Func<T, T> f) =>
        new("generic-any-select-select", Gate.Zero, () => a.Select(f).Select(f).Any() ? 1 : 0);

    public static Scenario AnySelectWhere<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-any-select-where", Gate.Zero, () => a.Select(f).Where(p).Any() ? 1 : 0);

    public static Scenario NothingPassesAny<T>(T[] a, Func<T, bool> p) =>
        new("generic-nothing-passes-any", Gate.Zero, () => a.Select(x => x).Where(p).Any() ? 1 : 0);

    public static Scenario ListAnySelect<T>(List<T> a, Func<T, T> f) =>
        new("generic-list-any-select", Gate.Zero, () => a.Select(f).Any() ? 1 : 0);

    public static Scenario ListAnySelectSelect<T>(List<T> a, Func<T, T> f) =>
        new("generic-list-any-select-select", Gate.Zero, () => a.Select(f).Select(f).Any() ? 1 : 0);

    public static Scenario ListAnyWhere<T>(List<T> a, Func<T, bool> p) =>
        new("generic-list-any-where", Gate.Zero, () => a.Where(p).Any() ? 1 : 0);

    public static Scenario FirstWhere<T>(T[] a, Func<T, bool> p) =>
        new("generic-first-where", Gate.Zero, () => a.Where(p).First() is not null ? 1 : 0);

    public static Scenario FirstSelect<T>(T[] a, Func<T, int> f) =>
        new("generic-first-select", Gate.Zero, () => a.Select(f).First());

    public static Scenario FirstWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, int> f) =>
        new("generic-first-where-select", Gate.Zero, () => a.Where(p).Select(f).First());

    public static Scenario FirstSelectSelect<T, U>(T[] a, Func<T, U> f, Func<U, int> g) =>
        new("generic-first-select-select", Gate.Zero, () => a.Select(f).Select(g).First());

    public static Scenario FirstSelectWhere<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-first-select-where", Gate.Zero, () => a.Select(f).Where(p).First() is not null ? 1 : 0);

    public static Scenario ListFirstWhereSelect<T>(List<T> a, Func<T, bool> p, Func<T, int> f) =>
        new("generic-list-first-where-select", Gate.Zero, () => a.Where(p).Select(f).First());

    public static Scenario ListFirstSelectSelect<T>(List<T> a, Func<T, T> f, Func<T, int> g) =>
        new("generic-list-first-select-select", Gate.Zero, () => a.Select(f).Select(g).First());

    public static Scenario ListFirstSelectWhere<T>(List<T> a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-list-first-select-where", Gate.Zero, () => a.Select(f).Where(p).First() is not null ? 1 : 0);

    public static Scenario FirstOrDefaultWhere<T>(T[] a, Func<T, bool> p) =>
        new("generic-fod-where", Gate.Zero, () => a.Where(p).FirstOrDefault() is not null ? 1 : 0);

    public static Scenario NothingPassesFirstOrDefault<T>(T[] a, Func<T, bool> p) =>
        new("generic-nothing-passes-fod", Gate.Zero, () => a.Where(p).FirstOrDefault() is not null ? 1 : 0);

    public static Scenario FirstOrDefaultSelect<T>(T[] a, Func<T, int> f) =>
        new("generic-fod-select", Gate.Zero, () => a.Select(f).FirstOrDefault());

    public static Scenario FirstOrDefaultWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, int> f) =>
        new("generic-fod-where-select", Gate.Zero, () => a.Where(p).Select(f).FirstOrDefault());

    public static Scenario FirstOrDefaultSelectSelect<T, U>(T[] a, Func<T, U> f, Func<U, int> g) =>
        new("generic-fod-select-select", Gate.Zero, () => a.Select(f).Select(g).FirstOrDefault());

    public static Scenario FirstOrDefaultSelectWhere<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-fod-select-where", Gate.Zero, () => a.Select(f).Where(p).FirstOrDefault() is not null ? 1 : 0);

    public static Scenario ListFirstOrDefaultWhere<T>(List<T> a, Func<T, bool> p) =>
        new("generic-list-fod-where", Gate.Zero, () => a.Where(p).FirstOrDefault() is not null ? 1 : 0);

    public static Scenario ListFirstOrDefaultSelectSelect<T>(List<T> a, Func<T, T> f, Func<T, int> g) =>
        new("generic-list-fod-select-select", Gate.Zero, () => a.Select(f).Select(g).FirstOrDefault());

    public static Scenario LastWhere<T>(T[] a, Func<T, bool> p) =>
        new("generic-last-where", Gate.Zero, () => a.Where(p).Last() is not null ? 1 : 0);

    public static Scenario LastSelect<T>(T[] a, Func<T, int> f) =>
        new("generic-last-select", Gate.Zero, () => a.Select(f).Last());

    public static Scenario LastWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, int> f) =>
        new("generic-last-where-select", Gate.Zero, () => a.Where(p).Select(f).Last());

    public static Scenario LastSelectSelect<T, U>(T[] a, Func<T, U> f, Func<U, int> g) =>
        new("generic-last-select-select", Gate.Zero, () => a.Select(f).Select(g).Last());

    public static Scenario LastSelectWhere<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-last-select-where", Gate.Zero, () => a.Select(f).Where(p).Last() is not null ? 1 : 0);

    public static Scenario LastSelectWhereSelect<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, int> g) =>
        new("generic-last-select-where-select", Gate.Zero, () => a.Select(f).Where(p).Select(g).Last());

    public static Scenario ListLastWhereSelect<T>(List<T> a, Func<T, bool> p, Func<T, int> f) =>
        new("generic-list-last-where-select", Gate.Zero, () => a.Where(p).Select(f).Last());

    public static Scenario ListLastSelectSelect<T>(List<T> a, Func<T, T> f, Func<T, int> g) =>
        new("generic-list-last-select-select", Gate.Zero, () => a.Select(f).Select(g).Last());

    public static Scenario ListLastSelectWhere<T>(List<T> a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-list-last-select-where", Gate.Zero, () => a.Select(f).Where(p).Last() is not null ? 1 : 0);

    public static Scenario ListLastSelectWhereSelect<T>(List<T> a, Func<T, T> f, Func<T, bool> p, Func<T, int> g) =>
        new("generic-list-last-select-where-select", Gate.Zero, () => a.Select(f).Where(p).Select(g).Last());

    public static Scenario LastOrDefaultWhere<T>(T[] a, Func<T, bool> p) =>
        new("generic-lod-where", Gate.Zero, () => a.Where(p).LastOrDefault() is not null ? 1 : 0);

    public static Scenario NothingPassesLastOrDefault<T>(T[] a, Func<T, bool> p) =>
        new("generic-nothing-passes-lod", Gate.Zero, () => a.Where(p).LastOrDefault() is not null ? 1 : 0);

    public static Scenario LastOrDefaultSelect<T>(T[] a, Func<T, int> f) =>
        new("generic-lod-select", Gate.Zero, () => a.Select(f).LastOrDefault());

    public static Scenario LastOrDefaultWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, int> f) =>
        new("generic-lod-where-select", Gate.Zero, () => a.Where(p).Select(f).LastOrDefault());

    public static Scenario LastOrDefaultSelectSelect<T, U>(T[] a, Func<T, U> f, Func<U, int> g) =>
        new("generic-lod-select-select", Gate.Zero, () => a.Select(f).Select(g).LastOrDefault());

    public static Scenario LastOrDefaultSelectWhere<T>(T[] a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-lod-select-where", Gate.Zero, () => a.Select(f).Where(p).LastOrDefault() is not null ? 1 : 0);

    public static Scenario ListLastOrDefaultWhere<T>(List<T> a, Func<T, bool> p) =>
        new("generic-list-lod-where", Gate.Zero, () => a.Where(p).LastOrDefault() is not null ? 1 : 0);

    public static Scenario ListLastOrDefaultSelectSelect<T>(List<T> a, Func<T, T> f, Func<T, int> g) =>
        new("generic-list-lod-select-select", Gate.Zero, () => a.Select(f).Select(g).LastOrDefault());

    public static Scenario ListLastOrDefaultSelectWhere<T>(List<T> a, Func<T, T> f, Func<T, bool> p) =>
        new("generic-list-lod-select-where", Gate.Zero, () => a.Select(f).Where(p).LastOrDefault() is not null ? 1 : 0);
}
