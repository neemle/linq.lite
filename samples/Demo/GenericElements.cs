static class GenericElements
{
    static int Int<T>(T value) => value is int v ? v : -1;

    public static Scenario ElementAtWhere<T>(T[] a, Func<T, bool> p, int index) =>
        new("generic-elementat-where", Gate.Zero, () => a.Where(p).ElementAt(index) is int v ? v : -1);

    public static Scenario ElementAtSelect<T>(T[] a, Func<T, T> f, int index) =>
        new("generic-elementat-select", Gate.Zero, () => a.Select(f).ElementAt(index) is int v ? v : -1);

    public static Scenario ElementAtWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, T> f, int index) =>
        new("generic-elementat-where-select", Gate.Zero, () => a.Where(p).Select(f).ElementAt(index) is int v ? v : -1);

    public static Scenario ElementAtSelectWhere<T>(T[] a, Func<T, T> f, Func<T, bool> p, int index) =>
        new("generic-elementat-select-where", Gate.Zero, () => a.Select(f).Where(p).ElementAt(index) is int v ? v : -1);

    public static Scenario ElementAtSelectSelect<T>(T[] a, Func<T, T> f, int index) =>
        new("generic-elementat-select-select", Gate.Zero, () => Int(a.Select(f).Select(f).ElementAt(index)));

    public static Scenario EaodWhere<T>(T[] a, Func<T, bool> p, int index) =>
        new("generic-eaod-where", Gate.Zero, () => a.Where(p).ElementAtOrDefault(index) is int v ? v : -1);

    public static Scenario EaodSelect<T>(T[] a, Func<T, T> f, int index) =>
        new("generic-eaod-select", Gate.Zero, () => a.Select(f).ElementAtOrDefault(index) is int v ? v : -1);

    public static Scenario EaodWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, T> f, int index) =>
        new("generic-eaod-where-select", Gate.Zero, () => Int(a.Where(p).Select(f).ElementAtOrDefault(index)));

    public static Scenario EaodSelectWhere<T>(T[] a, Func<T, T> f, Func<T, bool> p, int index) =>
        new("generic-eaod-select-where", Gate.Zero, () => Int(a.Select(f).Where(p).ElementAtOrDefault(index)));

    public static Scenario EaodSelectSelect<T>(T[] a, Func<T, T> f, int index) =>
        new("generic-eaod-select-select", Gate.Zero, () => Int(a.Select(f).Select(f).ElementAtOrDefault(index)));

    public static Scenario ContainsWhere<T>(T[] a, Func<T, bool> p, T value) =>
        new("generic-contains-where", Gate.Zero, () => a.Where(p).Contains(value) ? 1 : 0);

    public static Scenario ContainsSelect<T>(T[] a, Func<T, T> f, T value) =>
        new("generic-contains-select", Gate.Zero, () => a.Select(f).Contains(value) ? 1 : 0);

    public static Scenario ContainsWhereSelect<T>(T[] a, Func<T, bool> p, Func<T, T> f, T value) =>
        new("generic-contains-where-select", Gate.Zero, () => a.Where(p).Select(f).Contains(value) ? 1 : 0);

    public static Scenario ContainsSelectWhere<T>(T[] a, Func<T, T> f, Func<T, bool> p, T value) =>
        new("generic-contains-select-where", Gate.Zero, () => a.Select(f).Where(p).Contains(value) ? 1 : 0);

    public static Scenario ContainsSelectSelect<T>(T[] a, Func<T, T> f, T value) =>
        new("generic-contains-select-select", Gate.Zero, () => a.Select(f).Select(f).Contains(value) ? 1 : 0);

    public static Scenario ListElementAtWhere<T>(List<T> a, Func<T, bool> p, int index) =>
        new("generic-list-elementat-where", Gate.Zero, () => a.Where(p).ElementAt(index) is int v ? v : -1);

    public static Scenario ListElementAtSelect<T>(List<T> a, Func<T, T> f, int index) =>
        new("generic-list-elementat-select", Gate.Zero, () => a.Select(f).ElementAt(index) is int v ? v : -1);

    public static Scenario ListEaodSelectWhere<T>(List<T> a, Func<T, T> f, Func<T, bool> p, int index) =>
        new("generic-list-eaod-select-where", Gate.Zero, () => Int(a.Select(f).Where(p).ElementAtOrDefault(index)));

    public static Scenario ListContainsWhere<T>(List<T> a, Func<T, bool> p, T value) =>
        new("generic-list-contains-where", Gate.Zero, () => a.Where(p).Contains(value) ? 1 : 0);

    public static Scenario ListContainsSelectSelect<T>(List<T> a, Func<T, T> f, T value) =>
        new("generic-list-contains-select-select", Gate.Zero, () => a.Select(f).Select(f).Contains(value) ? 1 : 0);
}
