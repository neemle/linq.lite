static class GenericSelectChains
{
    public static Scenario Count1Empty<T>(T[] a, Func<T, T> f) =>
        new("generic-select1-empty-count", Gate.Zero, () => a.Select(f).Count());

    public static Scenario Eaod1Empty<T>(T[] a, Func<T, T> f, Func<T, long> n) =>
        new("generic-select1-empty-eaod", Gate.Zero, () => n(a.Select(f).ElementAtOrDefault(0)!));

    public static Scenario Count1One<T>(T[] a, Func<T, T> f) =>
        new("generic-select1-one-count", Gate.Zero, () => a.Select(f).Count());

    public static Scenario Eaod1One<T>(T[] a, Func<T, T> f, Func<T, long> n) =>
        new("generic-select1-one-eaod", Gate.Zero, () => n(a.Select(f).ElementAtOrDefault(0)!));

    public static Scenario Count8Empty<T>(T[] a, Func<T, T> f) =>
        new("generic-select8-empty-count", Gate.Zero, () => a
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Count());

    public static Scenario Eaod8Empty<T>(T[] a, Func<T, T> f, Func<T, long> n) =>
        new("generic-select8-empty-eaod", Gate.Zero, () => n(a
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).ElementAtOrDefault(0)!));

    public static Scenario Count8One<T>(T[] a, Func<T, T> f) =>
        new("generic-select8-one-count", Gate.Zero, () => a
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Count());

    public static Scenario Eaod8One<T>(T[] a, Func<T, T> f, Func<T, long> n) =>
        new("generic-select8-one-eaod", Gate.Zero, () => n(a
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).ElementAtOrDefault(0)!));

    public static Scenario Count64Empty<T>(T[] a, Func<T, T> f) =>
        new("generic-select64-empty-count", Gate.Zero, () => a
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Count());

    public static Scenario Eaod64Empty<T>(T[] a, Func<T, T> f, Func<T, long> n) =>
        new("generic-select64-empty-eaod", Gate.Zero, () => n(a
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).ElementAtOrDefault(0)!));

    public static Scenario Count64One<T>(T[] a, Func<T, T> f) =>
        new("generic-select64-one-count", Gate.Zero, () => a
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Count());

    public static Scenario Eaod64One<T>(T[] a, Func<T, T> f, Func<T, long> n) =>
        new("generic-select64-one-eaod", Gate.Zero, () => n(a
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f)
            .Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).Select(f).ElementAtOrDefault(0)!));
}
