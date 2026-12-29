// Arrays of pointers and of function pointers as elements.
static unsafe class PointerChains
{
    public static Scenario[] All() => Over(
        [new int*[1], new int*[0], new int*[2]],
        [new delegate*<int, int>[1], new delegate*<int, int>[0]]);

    private static Scenario[] Over(int*[][] rows, delegate*<int, int>[][] calls) =>
    [
        new("pointer-array-where-count", Gate.Zero, () => rows.Where(x => x.Length > 0).Count()),
        new("pointer-array-select-sum", Gate.Zero, () => rows.Select(x => x.Length).Sum()),
        new("pointer-array-where-tolist", Gate.NoMore, () => rows.Where(x => x.Length > 0).ToList().Count),
        new("function-pointer-array-where-count", Gate.Zero, () => calls.Where(x => x.Length > 0).Count()),
        new("function-pointer-array-select-sum", Gate.Zero, () => calls.Select(x => x.Length).Sum()),
        new("function-pointer-array-where-toarray", Gate.NoMore, () => calls.Where(x => x.Length > 0)
            .ToArray().Length),
    ];
}
