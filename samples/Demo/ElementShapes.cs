// Element types by their spelling, tuples, inner arrays and nested names; and chains behind a conditional access.
static class ElementShapes
{
    public static Scenario[] All(int[] data, List<int> list, string[] words)
    {
        var pairs = Array.ConvertAll(data, x => (a: x, b: x + 1));
        int[][,] grids = [new int[1, 1], new int[2, 2], new int[1, 3]];
        var parts = Array.ConvertAll(data, x => new Box<int>.Part(x));
        var named = Array.ConvertAll(data, x => new @event(x));
        return
        [
            .. Spelled(data, words, [.. words], pairs),
            .. Tuples(pairs, [.. pairs]),
            .. Grids(grids, [.. grids]),
            .. Named(data, parts, named),
            .. Conditional(data, list, data.Length > 100 ? data : null),
            .. Wider(words),
        ];
    }

    // A string[] read as object: System.Linq takes its array path, and the array it returns is an object[].
    private static Scenario[] Wider(string[] words) =>
    [
        new("wider-array-where-count", Gate.Zero, () => words.Where<object>(o => ((string)o).Length > 1).Count()),
        new("wider-array-select-sum", Gate.Zero, () => words.Select<object, int>(o => ((string)o).Length).Sum()),
        new("wider-array-where-toarray", Gate.NoMore, Elements: () =>
            words.Where<object>(o => ((string)o).Length > 1).ToArray()),
        new("wider-array-select-tolist", Gate.NoMore, () => words.Select<object, object>(o => o).ToList().Count),
    ];

    // The delegate's type differs from the element's only in nullability or in tuple element names.
    private static Scenario[] Spelled(int[] data, string[] words, List<string> wordList, (int a, int b)[] pairs)
    {
        Func<string?, int> length = s => s?.Length ?? 0;
        Func<string?, bool> filled = s => s?.Length > 1;
        Func<(int, int), bool> positive = p => p.Item1 > 2;
        return
        [
            new("spelled-nullable-select-sum", Gate.Zero, () => words.Select(length).Sum()),
            new("spelled-nullable-list-where-count", Gate.Zero, () => wordList.Where(filled).Count()),
            new("spelled-tuple-names-where-count", Gate.Zero, () => pairs.Where(positive).Count()),
            new("spelled-tuple-names-first", Gate.Zero, () => data
                .Select(x => (a: x, b: x + 1)).Where(positive).First().Item1),
        ];
    }

    private static Scenario[] Tuples((int a, int b)[] pairs, List<(int a, int b)> listed) =>
    [
        new("tuple-where-count", Gate.Zero, () => pairs.Where(p => p.a > 2).Count()),
        new("tuple-list-where-select-sum", Gate.Zero, () => listed.Where(p => p.a > 2).Select(p => p.b).Sum()),
        new("tuple-where-last", Gate.Zero, () => pairs.Where(p => p.a > 2).Last().b),
        new("tuple-where-tolist", Gate.NoMore, () => pairs.Where(p => p.a > 2).ToList().Count),
        new("tuple-list-where-toarray", Gate.NoMore, () => listed.Where(p => p.a > 2).ToArray().Length),
        new("tuple-select-to-hash-set", Gate.NoMore, () => pairs.Select(p => p).ToHashSet().Count),
        new("tuple-take-to-dictionary",Gate.NoMore, () => pairs
            .Take(3).ToDictionary(p => p.a).Count),
        new("tuple-select-sequence-equal", Gate.NoMore, () => pairs.Select(p => p).SequenceEqual(listed) ? 1 : 0),
    ];

    private static Scenario[] Grids(int[][,] grids, List<int[,]> listed) =>
    [
        new("grid-element-where-count", Gate.Zero, () => grids.Where(g => g.Length > 1).Count()),
        new("grid-element-list-select-sum", Gate.Zero, () => listed.Select(g => g.Length).Sum()),
        new("grid-element-where-tolist", Gate.NoMore, () => grids.Where(g => g.Length > 1).ToList().Count),
    ];

    // A member of a constructed generic type, and names that need the verbatim prefix.
    private static Scenario[] Named(int[] data, Box<int>.Part[] parts, @event[] named)
    {
        Func<int, Box<int>.Part> made = x => new Box<int>.Part(x);
        return
        [
            new("nested-generic-where-count", Gate.Zero, () => parts.Where(p => p.V > 2).Count()),
            new("nested-generic-select-last", Gate.NoMore, () => data.Select(made).Last().V),
            new("nested-generic-where-toarray", Gate.NoMore, () => parts.Where(p => p.V > 2).ToArray().Length),
            new("keyword-type-where-count", Gate.Zero, () => named.Where(e => e.V > 2).Count()),
            new("keyword-tuple-name-select-sum", Gate.Zero, () => data
                .Select(x => (@int: x, @class: x + 1)).Select(t => t.@class).Sum()),
        ];
    }

    // The third source is null: no lambda and no argument is reached.
    private static Scenario[] Conditional(int[]? data, List<int>? list, int[]? absent) =>
    [
        new("conditional-where-count", Gate.Zero, () => data?.Where(x => x > 2).Count() ?? -1),
        new("conditional-twice-where-count", Gate.Zero, () => data?.Where(x => x > 2)?.Count() ?? -1),
        .. ConditionalOthers(list, absent),
    ];

    private static Scenario[] ConditionalOthers(List<int>? list, int[]? absent) =>
    [
        new("conditional-list-where-select-sum", Gate.Zero, () =>
            list?.Where(x => x > 2).Select(x => x * 2).Sum() ?? -1),
        new("conditional-list-select-tolist", Gate.NoMore, Items: () =>
            list?.Select(x => x + 1).ToList()!, Capacity: false),
        new("conditional-null-where-count", Gate.Zero, () => absent?.Where(x => x > 2).Count() ?? -1),
    ];

    private static class Box<T>
    {
        public sealed class Part(T value)
        {
            public T V => value;
        }
    }

    private sealed class @event(int value)
    {
        public int V => value;
    }
}
