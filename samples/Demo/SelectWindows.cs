// Skip and Take around a Select: one scenario per answer form of the window over a select, per root where its walk
// differs, per run-time rule, the generic layout, and the collections at two sizes.
static class SelectWindows
{
    public static Scenario[] All(int[] data, List<int> list, int[] hundred, List<int> hundredList) =>
    [
        new("select-window-skip-count", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Count()),
        new("select-window-take-first", Gate.Zero, () => data.Select(x => x + 1).Take(5).First()),
        new("window-select-any", Gate.Zero, () => data.Skip(2).Select(x => x + 1).Any() ? 1 : 0),
        new("window-select-last", Gate.Zero, () => data.Skip(2).Take(5).Select(x => x + 1).Last()),
        new("window-select-last-or-default", Gate.Zero, () => data.Skip(20).Select(x => x + 1).LastOrDefault()),
        new("select-window-elementat", Gate.Zero, () => data.Select(x => x + 1).Skip(2).ElementAt(2)),
        new("select-window-sum", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Take(5).Sum()),
        new("select-window-min", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Take(5).Min()),
        new("select-window-max", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Take(5).Max()),
        new("select-window-aggregate", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Take(5)
            .Aggregate((t, x) => t * 31 + x)),
        new("select-window-aggregate-seed", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Take(5)
            .Aggregate(100, (t, x) => t * 31 + x)),
        new("select-window-aggregate-selector", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Take(5)
            .Aggregate(100, (t, x) => t * 31 + x, t => t + 1)),
        new("select-window-contains", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Contains(10) ? 1 : 0),
        new("select-window-single", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Take(1).Single()),
        new("select-window-firstp", Gate.Zero, () => data.Select(x => x + 1).Skip(2).First(x => x > 5)),
        new("select-window-singlep", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Single(x => x > 9)),
        new("select-window-lastp", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Last(x => x > 4)),
        new("select-window-toarray", Gate.NoMore, Elements: () => data.Select(x => x + 1).Skip(2).Take(5)
            .ToArray()),
        new("select-window-tolist", Gate.NoMore, Items: () => data.Select(x => x + 1).Skip(2).Take(5).ToList(),
            Capacity: false),
        new("select-window-past-length", Gate.Zero, () => data.Select(x => x + 1).Skip(20).FirstOrDefault()),
        new("select-window-covering-take", Gate.Zero, () => data.Select(x => x + 1).Take(50).Skip(20).Count()),
        new("list-select-window-skip-count", Gate.Zero, () => list.Select(x => x + 1).Skip(2).Count()),
        new("list-select-window-take-first", Gate.Zero, () => list.Select(x => x + 1).Take(5).First()),
        new("list-window-select-last", Gate.Zero, () => list.Skip(2).Take(5).Select(x => x + 1).Last()),
        new("list-select-window-sum", Gate.Zero, () => list.Select(x => x + 1).Skip(2).Take(5).Sum()),
        new("list-select-window-toarray", Gate.NoMore, Elements: () => list.Select(x => x + 1).Skip(2).ToArray()),
        new("list-select-window-past-end", Gate.Zero, () => list.Select(x => x + 1).Skip(20).Count()),
        new("list-select-dead-skip-sum", Gate.Zero, () => list.Select(x => x + 1).Skip(0).Sum()),
        new("list-select-dead-skip-tolist", Gate.NoMore, Items: () => list.Select(x => x + 1).Skip(-1).ToList(),
            Capacity: false),
        new("hundred-select-window-toarray", Gate.NoMore, Elements: () => hundred.Select(x => x + 1).Skip(10)
            .Take(80).ToArray()),
        new("hundred-list-select-window-tolist", Gate.NoMore, Items: () => hundredList.Select(x => x + 1).Skip(10)
            .Take(80).ToList(), Capacity: false),
        new("hundred-list-select-window-sum", Gate.Zero, () => hundredList.Select(x => x + 1).Skip(10).Take(80)
            .Sum()),
        GenericSkipAfterSelect(data),
        GenericSelectAfterSkip(list),
    ];

    private static Scenario GenericSkipAfterSelect<T>(T[] a) =>
        new("generic-select-window-count", Gate.Zero, () => a.Select(x => (x, x)).Skip(2).Take(5).Count());

    private static Scenario GenericSelectAfterSkip<T>(List<T> a) =>
        new("generic-list-window-select-first", Gate.Zero, () => a.Skip(2).Select(x => (x, x)).First().Item1 is null
            ? 0 : 1);
}
