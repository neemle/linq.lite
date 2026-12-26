// Element types no generated file can name: anonymous and private ones; and an item and an operand at generic sites.
#pragma warning disable CS0612
static class CarriedChains
{
    public static Scenario[] All(int[] data, List<int> list, string[] words)
    {
        var marks = Array.ConvertAll(data, x => new { V = x });
        var rows = Listed(marks);
        var seed = new { S = 0 };
        return
        [
            new("carried-where-count", Gate.Zero, () => marks.Where(m => m.V > 2).Count()),
            new("carried-list-where-last", Gate.Zero, () => rows.Where(m => m.V > 2).Last().V),
            new("carried-select-where-count", Gate.NoMore, () => data
                .Select(x => new { V = x }).Where(m => m.V > 2).Count()),
            new("carried-where-select-last", Gate.NoMore, () => data
                .Where(x => x > 2).Select(x => new { V = x * 2 }).Last().V),
            new("carried-struct-select-where-count", Gate.Zero, () => words
                .Select(w => new Mark(w.Length)).Where(m => m.V > 1).Count()),
            new("carried-list-struct-select-select-last", Gate.Zero, () => list
                .Select(x => x + 1).Select(x => new Mark(x)).Last().V),
            new("carried-seed-select-aggregate", Gate.NoMore, () => list
                .Select(x => x + 1).Aggregate(seed, (t, x) => new { S = t.S + x }).S),
            new("carried-append-tolist-count", Gate.NoMore, () => marks.Append(new { V = 7 }).ToList().Count),
            new("carried-hidden-select-select-sum", Gate.NoMore, () => data
                .Select(x => new { V = x }).Select(m => m.V).Sum()),
            new("carried-hidden-list-root-count", Gate.NoMore, () => rows.Select(m => m.V).Count(v => v > 2)),
            new("carried-obsolete-select-where-count", Gate.NoMore, () => data
                .Select(x => new Old(x)).Where(o => o.V > 2).Count()),
            new("carried-hidden-skip-aggregate", Gate.NoMore, () => rows
                .Select(m => m.V).Skip(1).Aggregate(seed, (t, x) => new { S = t.S + x }).S),
            AppendCount(data, 7),
            ConcatToList(list, data),
            .. Dynamic(data, Array.ConvertAll(data, x => (dynamic)x)),
        ];
    }

    // dynamic as a type argument of a statically bound chain; no lambda calls a member of a dynamic value.
    private static Scenario[] Dynamic(int[] data, dynamic[] boxed)
    {
        var listed = Listed(boxed);
        return
        [
            new("dynamic-where-count", Gate.Zero, () => boxed.Where(x => x is int and > 2).Count()),
            new("dynamic-list-where-select-count", Gate.Zero, () => listed
                .Where(x => x is int and > 2).Select(x => (object)x).Count()),
            new("dynamic-where-last", Gate.Zero, () => (int)(object)boxed.Where(x => x is int and > 2).Last()),
            new("dynamic-result-where-count", Gate.NoMore, () => data
                .Select(x => (dynamic)x).Where(x => x is int and > 2).Count()),
            new("dynamic-result-countp", Gate.NoMore, () => data
                .Select(x => (dynamic)x).Count(x => x is int and > 2)),
            new("dynamic-result-first", Gate.NoMore, () => (int)(object)data.Select(x => (dynamic)x).First()),
            new("dynamic-result-tolist", Gate.NoMore, () => data.Select(x => (dynamic)x).ToList().Count),
            new("dynamic-result-toarray", Gate.NoMore, () => data.Select(x => (dynamic)x).ToArray().Length),
        ];
    }

    private static List<T> Listed<T>(T[] items) => [.. items];

    private static Scenario AppendCount<T>(T[] a, T item) =>
        new("generic-append-count", Gate.Zero, () => a.Append(item).Count());

    private static Scenario ConcatToList(List<int> a, int[] b) => Concatenated(a, b, all => all);

    private static Scenario Concatenated<T>(List<T> a, T[] b, Func<List<T>, List<int>> shown) =>
        new("generic-list-concat-tolist", Gate.NoMore, Items: () => shown(a.Concat(b).ToList()), Capacity: false);

    [System.Obsolete]
    private readonly struct Old(int v)
    {
        public int V => v;
    }

    private readonly struct Mark(int v)
    {
        public int V => v;
    }
}
