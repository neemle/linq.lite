static class GenericAggregates
{
    public static Scenario FoldWhere<T>(T[] a, Func<T, bool> p, Func<T, T, T> f) =>
        new("generic-aggregate-where", Gate.Zero, () => a.Where(p).Aggregate(f) is int v ? v : -1);

    public static Scenario SeedWhere<T>(T[] a, Func<T, bool> p, Func<int, T, int> f) =>
        new("generic-aggregate-seed-where", Gate.Zero, () => a.Where(p).Aggregate(100, f));

    public static Scenario SelectorWhere<T>(T[] a, Func<T, bool> p, Func<int, T, int> f, Func<int, int> r) =>
        new("generic-aggregate-selector-where", Gate.Zero, () => a.Where(p).Aggregate(100, f, r));

    public static Scenario FoldSelect<T>(T[] a, Func<T, int> d, Func<int, int, int> f) =>
        new("generic-aggregate-select", Gate.Zero, () => a.Select(d).Aggregate(f));

    public static Scenario SeedSelect<T>(T[] a, Func<T, int> d, Func<int, int, int> f) =>
        new("generic-aggregate-seed-select", Gate.Zero, () => a.Select(d).Aggregate(100, f));

    public static Scenario SelectorSelect<T>(T[] a, Func<T, int> d, Func<int, int, int> f, Func<int, int> r) =>
        new("generic-aggregate-selector-select", Gate.Zero, () => a.Select(d).Aggregate(100, f, r));

    public static Scenario FoldWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, int> d, Func<int, int, int> f) =>
        new("generic-aggregate-where-select", Gate.Zero, () => a.Where(p).Select(d).Aggregate(f));

    public static Scenario SeedWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, int> d, Func<int, int, int> f) =>
        new("generic-aggregate-seed-where-select", Gate.Zero, () => a.Where(p).Select(d).Aggregate(100, f));

    public static Scenario SelectorWhereSelect<T>(
        T[] a, Func<T, bool> p, Func<T, int> d, Func<int, int, int> f, Func<int, int> r) =>
        new("generic-aggregate-selector-where-select", Gate.Zero, () => a.Where(p).Select(d).Aggregate(100, f, r));

    public static Scenario FoldSelectWhere<T>(T[] a, Func<T, int> d, Func<int, bool> q, Func<int, int, int> f) =>
        new("generic-aggregate-select-where", Gate.Zero, () => a.Select(d).Where(q).Aggregate(f));

    public static Scenario SeedSelectWhere<T>(T[] a, Func<T, int> d, Func<int, bool> q, Func<int, int, int> f) =>
        new("generic-aggregate-seed-select-where", Gate.Zero, () => a.Select(d).Where(q).Aggregate(100, f));

    public static Scenario SelectorSelectWhere<T>(
        T[] a, Func<T, int> d, Func<int, bool> q, Func<int, int, int> f, Func<int, int> r) =>
        new("generic-aggregate-selector-select-where", Gate.Zero, () => a.Select(d).Where(q).Aggregate(100, f, r));

    public static Scenario FoldSelectSelect<T>(T[] a, Func<T, int> d, Func<int, int> e, Func<int, int, int> f) =>
        new("generic-aggregate-select-select", Gate.Zero, () => a.Select(d).Select(e).Aggregate(f));

    public static Scenario SeedSelectSelect<T>(T[] a, Func<T, int> d, Func<int, int> e, Func<int, int, int> f) =>
        new("generic-aggregate-seed-select-select", Gate.Zero, () => a.Select(d).Select(e).Aggregate(100, f));

    public static Scenario SelectorSelectSelect<T>(
        T[] a, Func<T, int> d, Func<int, int> e, Func<int, int, int> f, Func<int, int> r) =>
        new("generic-aggregate-selector-select-select", Gate.Zero, () => a.Select(d).Select(e).Aggregate(100, f, r));

    public static Scenario ListFoldWhere<T>(List<T> a, Func<T, bool> p, Func<T, T, T> f) =>
        new("generic-list-aggregate-where", Gate.Zero, () => a.Where(p).Aggregate(f) is int v ? v : -1);

    public static Scenario ListSeedWhere<T>(List<T> a, Func<T, bool> p, Func<int, T, int> f) =>
        new("generic-list-aggregate-seed-where", Gate.Zero, () => a.Where(p).Aggregate(100, f));

    public static Scenario ListSelectorWhere<T>(List<T> a, Func<T, bool> p, Func<int, T, int> f, Func<int, int> r) =>
        new("generic-list-aggregate-selector-where", Gate.Zero, () => a.Where(p).Aggregate(100, f, r));

    public static Scenario ListFoldSelect<T>(List<T> a, Func<T, int> d, Func<int, int, int> f) =>
        new("generic-list-aggregate-select", Gate.Zero, () => a.Select(d).Aggregate(f));

    public static Scenario ListSeedSelect<T>(List<T> a, Func<T, int> d, Func<int, int, int> f) =>
        new("generic-list-aggregate-seed-select", Gate.Zero, () => a.Select(d).Aggregate(100, f));

    public static Scenario ListSelectorSelect<T>(List<T> a, Func<T, int> d, Func<int, int, int> f, Func<int, int> r) =>
        new("generic-list-aggregate-selector-select", Gate.Zero, () => a.Select(d).Aggregate(100, f, r));

    public static Scenario OpenSelect<T>(T[] a, Func<T, T> d, Func<T, T, T> f, T seed) =>
        new("generic-aggregate-open-select", Gate.Zero, () => a.Select(d).Aggregate(seed, f) is int v ? v : -1);
}
