// Enumerable.Range and Repeat at a generic call site: only the method that holds the chain names the element type.
static class GenericGenerators
{
    public static Scenario[] All() =>
    [
        RepeatToList("four", x => x.Length),
        RepeatToArray(7),
        RepeatSelectToList(7, x => x + 1, x => x),
        RangeSelectToList(x => x > 5 ? "high" : "low", x => x.Length),
        RangeSelectToArray(x => x > 5 ? "high" : "low"),
        RangeWhereSelectToList(x => x > 5, x => x > 8 ? "high" : "low"),
        RangeSelectFirstOrDefault(x => x > 5 ? "high" : "low", x => x == "high", x => x.Length),
    ];

    static Scenario RepeatToList<T>(T value, Func<T, long> n) =>
        new("generic-repeat-tolist", Gate.NoMore, () => n(Enumerable.Repeat(value, 5).ToList()[4]));

    static Scenario RepeatToArray<T>(T value) =>
        new("generic-repeat-toarray", Gate.NoMore, Elements: () => Enumerable.Repeat(value, 5).ToArray());

    static Scenario RepeatSelectToList<T>(T value, Func<T, T> f, Func<T, long> n) =>
        new("generic-repeat-select-tolist", Gate.NoMore, () => n(Enumerable.Repeat(value, 5).Select(f).ToList()[4]));

    static Scenario RangeSelectToList<T>(Func<int, T> make, Func<T, long> n) =>
        new("generic-range-select-tolist", Gate.NoMore, () => n(Enumerable.Range(3, 10).Select(make).ToList()[9]));

    static Scenario RangeSelectToArray<T>(Func<int, T> make) =>
        new("generic-range-select-toarray", Gate.NoMore,
            Elements: () => Enumerable.Range(3, 10).Select(make).ToArray());

    static Scenario RangeWhereSelectToList<T>(Func<int, bool> p, Func<int, T> make) =>
        new("generic-range-where-select-tolist", Gate.NoMore, () => Enumerable.Range(3, 10).Where(p).Select(make)
            .ToList().Count);

    static Scenario RangeSelectFirstOrDefault<T>(Func<int, T> make, Func<T, bool> p, Func<T, long> n) =>
        new("generic-range-select-firstordefault", Gate.Zero,
            () => n(Enumerable.Range(3, 10).Select(make).FirstOrDefault(p)!));
}
