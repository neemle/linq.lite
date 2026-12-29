// Element types a generated file cannot find by name: file-local ones, and one with a ref-struct-allowing parameter.
readonly struct FiledChains
{
    public static Scenario[] All(int[] data)
    {
        var filed = Array.ConvertAll(data, x => new Filed(x));
        return
        [
            new("carried-file-where-count", Gate.Zero, () => filed.Where(f => f.V > 2).Count()),
            new("carried-file-select-where-count", Gate.NoMore, () => data
                .Select(x => new Filed(x)).Where(f => f.V > 2).Count()),
            new("carried-file-select-tolist-count", Gate.NoMore, () => data
                .Select(x => new Filed(x)).ToList().Count),
            new("carried-file-struct-select-where-count", Gate.Zero, () => data
                .Select(x => new FiledValue(x)).Where(f => f.V > 2).Count()),
            Guarded(Array.ConvertAll(data, x => (Func<ReadOnlySpan<char>, int>)(_ => x))),
        ];
    }

    private static Scenario Guarded<T>(Func<T, int>[] all)
        where T : allows ref struct =>
        new("carried-ref-struct-where-count", Gate.Zero, () => all.Where(f => f(default!) > 2).Count());
}

file sealed class Filed(int v)
{
    public int V => v;
}

file readonly struct FiledValue(int v)
{
    public int V => v;
}
