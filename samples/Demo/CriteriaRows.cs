// Shapes a work item asks to measure, in bytes and instructions, that no other group of the demo holds.
static class CriteriaRows
{
    public static Scenario[] All(int[] data, List<int> list, HashSet<int> set) =>
    [
        .. PastTheSkipBound(data, list),
        .. OtherOperand(data, list, set),
        .. Extremes(data, list),
        .. Folds(data),
        .. Predicates(data, list),
        .. OneElementTuples(data),
    ];

    // Four Skips that each may be absent are more run-time variants than a chain builds a tree for.
    private static Scenario[] PastTheSkipBound(int[] data, List<int> list) =>
    [
        new("skips-past-bound-sum", Gate.Zero, () => data
            .Where(x => x > 0).Select(x => x + 1).Skip(1)
            .Where(x => x > 1).Select(x => x + 1).Skip(1)
            .Where(x => x > 2).Select(x => x + 1).Skip(1)
            .Where(x => x > 3).Select(x => x + 1).Skip(1)
            .Sum()),
        new("list-skips-past-bound-count", Gate.Zero, () => list
            .Where(x => x > 0).Select(x => x + 1).Skip(1)
            .Where(x => x > 1).Select(x => x + 1).Skip(1)
            .Where(x => x > 2).Select(x => x + 1).Skip(1)
            .Where(x => x > 3).Select(x => x + 1).Skip(1)
            .Count()),
        new("list-select-skips-past-bound-count", Gate.Zero, () => list
            .Select(x => x + 1).Skip(1)
            .Where(x => x > 1).Select(x => x + 1).Skip(1)
            .Where(x => x > 2).Select(x => x + 1).Skip(1)
            .Where(x => x > 3).Select(x => x + 1).Skip(1)
            .Count()),
        new("list-select-skips-past-bound-sum", Gate.Zero, () => list
            .Select(x => x + 1).Skip(1)
            .Where(x => x > 1).Select(x => x + 1).Skip(1)
            .Where(x => x > 2).Select(x => x + 1).Skip(1)
            .Where(x => x > 3).Select(x => x + 1).Skip(1)
            .Sum()),
    ];

    private static Scenario[] OtherOperand(int[] data, List<int> list, HashSet<int> set) =>
    [
        new("concat-set-operand-count", Gate.NoMore, () => data.Concat(set).Count()),
        new("concat-set-operand-sum", Gate.NoMore, () => data.Concat(set).Sum()),
        new("list-concat-set-operand-tolist", Gate.NoMore, Items: () => list.Concat(set).ToList(), Capacity: false),
    ];

    private static Scenario[] Extremes(int[] data, List<int> list) =>
    [
        new("window-select-long-min", Gate.Zero, () => data.Select(x => (long)x).Skip(2).Take(5).Min()),
        new("window-min-selector", Gate.Zero, () => data.Skip(2).Take(5).Min(x => x * 2)),
        new("window-max-comparer", Gate.Zero, () => data.Skip(2).Take(5).Max(Comparer<int>.Default)),
        new("list-where-skip-max-selector", Gate.Zero, () => list.Where(x => x > 2).Skip(1).Max(x => x * 2L)),
    ];

    // Count, Any and All with a predicate over a skip and take of a filter, and over a Select behind one.
    private static Scenario[] Predicates(int[] data, List<int> list) =>
    [
        new("where-skip-take-countp", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Count(x => x > 4)),
        new("where-skip-take-anyp", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Any(x => x > 8) ? 1 : 0),
        new("list-where-skip-take-allp", Gate.Zero, () => list.Where(x => x > 2).Skip(1).Take(3)
            .All(x => x > 0) ? 1 : 0),
        new("where-page-select-countp", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).Count(x => x > 8)),
        new("list-where-page-select-anyp", Gate.Zero, () => list.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).Any(x => x > 16) ? 1 : 0),
        new("where-page-select-allp", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).All(x => x > 0) ? 1 : 0),
    ];

    private static Scenario[] OneElementTuples(int[] data)
    {
        var singles = Array.ConvertAll(data, x => ValueTuple.Create(new { V = x }));
        return
        [
            new("one-element-tuple-where-count", Gate.Zero, () => singles.Where(t => t.Item1.V > 2).Count()),
            new("one-element-tuple-select-sum", Gate.NoMore, () => singles.Select(t => t.Item1.V).Sum()),
        ];
    }

    private static Scenario[] Folds(int[] data) =>
    [
        new("window-aggregate-anonymous-seed", Gate.NoMore, () => data.Skip(2).Take(5)
            .Aggregate(new { S = 0 }, (t, x) => new { S = t.S + x }).S),
        new("where-skip-aggregate-anonymous-result", Gate.NoMore, () => data.Where(x => x > 2).Skip(1)
            .Aggregate(0, (t, x) => t + x, t => new { S = t }).S),
    ];
}
