// Skip and Take over a bare array or list: one scenario per answer form of the window, per root where its walk
// differs, per run-time rule, and the bulk copies at two sizes.
static class Windows
{
    public static Scenario[] All(int[] data, List<int> list, int[] hundred, List<int> hundredList) =>
    [
        new("window-skip-count", Gate.Zero, () => data.Skip(2).Count()),
        new("window-take-first", Gate.Zero, () => data.Take(5).First()),
        new("window-take-first-or-default", Gate.Zero, () => data.Skip(20).FirstOrDefault()),
        new("window-page-any", Gate.Zero, () => data.Skip(2).Take(5).Any() ? 1 : 0),
        new("window-page-last", Gate.Zero, () => data.Skip(2).Take(5).Last()),
        new("window-page-last-or-default", Gate.Zero, () => data.Skip(20).Take(5).LastOrDefault()),
        new("window-page-elementat", Gate.Zero, () => data.Skip(2).Take(5).ElementAt(2)),
        new("window-page-elementat-or-default", Gate.Zero, () => data.Skip(2).Take(5).ElementAtOrDefault(7)),
        new("window-one-single", Gate.Zero, () => data.Skip(2).Take(1).Single()),
        new("window-none-single-or-default", Gate.Zero, () => data.Skip(20).SingleOrDefault()),
        new("window-page-contains", Gate.Zero, () => data.Skip(2).Take(5).Contains(9) ? 1 : 0),
        new("window-page-sum", Gate.Zero, () => data.Skip(2).Take(5).Sum()),
        new("window-page-min", Gate.Zero, () => data.Skip(2).Take(5).Min()),
        new("window-page-max", Gate.Zero, () => data.Skip(2).Take(5).Max()),
        new("window-page-countp", Gate.Zero, () => data.Skip(2).Take(5).Count(x => x > 3)),
        new("window-page-anyp", Gate.Zero, () => data.Skip(2).Take(5).Any(x => x > 8) ? 1 : 0),
        new("window-page-all", Gate.Zero, () => data.Skip(2).Take(5).All(x => x > 0) ? 1 : 0),
        new("window-page-firstp", Gate.Zero, () => data.Skip(2).Take(5).First(x => x > 4)),
        new("window-page-firstp-or-default", Gate.Zero, () => data.Skip(2).Take(5).FirstOrDefault(x => x > 40)),
        new("window-page-lastp", Gate.Zero, () => data.Skip(2).Take(5).Last(x => x > 4)),
        new("window-page-lastp-or-default", Gate.Zero, () => data.Skip(2).Take(5).LastOrDefault(x => x > 40)),
        new("window-page-singlep", Gate.Zero, () => data.Skip(2).Take(5).Single(x => x > 5)),
        new("window-page-singlep-or-default", Gate.Zero, () => data.Skip(2).Take(5).SingleOrDefault(x => x > 40)),
        new("window-page-aggregate", Gate.Zero, () => data.Skip(2).Take(5).Aggregate((t, x) => t * 31 + x)),
        new("window-page-aggregate-seed", Gate.Zero, () => data.Skip(2).Take(5)
            .Aggregate(100, (t, x) => t * 31 + x)),
        new("window-page-aggregate-selector", Gate.Zero, () => data.Skip(2).Take(5)
            .Aggregate(100, (t, x) => t * 31 + x, t => t + 1)),
        new("window-page-toarray", Gate.NoMore, Elements: () => data.Skip(2).Take(5).ToArray()),
        new("window-page-tolist", Gate.NoMore, Items: () => data.Skip(2).Take(5).ToList()),
        new("window-collapsed-take-count", Gate.Zero, () => data.Take(0).Count()),
        new("window-collapsed-skip-count", Gate.Zero, () => data.Take(2).Skip(5).Count()),
        new("window-collapsed-toarray", Gate.NoMore, Elements: () => data.Take(2).Skip(5).ToArray()),
        new("hundred-window-toarray", Gate.NoMore, Elements: () => hundred.Skip(10).Take(80).ToArray()),
        new("hundred-window-tolist", Gate.NoMore, Items: () => hundred.Skip(10).Take(80).ToList()),
        new("hundred-window-contains", Gate.Zero, () => hundred.Skip(10).Take(80).Contains(50) ? 1 : 0),
        new("hundred-window-sum", Gate.Zero, () => hundred.Skip(10).Take(80).Sum()),
        new("list-window-skip-count", Gate.Zero, () => list.Skip(2).Count()),
        new("list-window-take-first", Gate.Zero, () => list.Take(5).First()),
        new("list-window-page-last", Gate.Zero, () => list.Skip(2).Take(5).Last()),
        new("list-window-page-elementat", Gate.Zero, () => list.Skip(2).Take(5).ElementAt(2)),
        new("list-window-one-single", Gate.Zero, () => list.Skip(2).Take(1).Single()),
        new("list-window-page-contains", Gate.Zero, () => list.Skip(2).Take(5).Contains(9) ? 1 : 0),
        new("list-window-page-sum", Gate.Zero, () => list.Skip(2).Take(5).Sum()),
        new("list-window-page-countp", Gate.Zero, () => list.Skip(2).Take(5).Count(x => x > 3)),
        new("list-window-page-lastp", Gate.Zero, () => list.Skip(2).Take(5).Last(x => x > 4)),
        new("list-window-page-toarray", Gate.NoMore, Elements: () => list.Skip(2).Take(5).ToArray()),
        new("list-window-page-tolist", Gate.NoMore, Items: () => list.Skip(2).Take(5).ToList()),
        new("list-window-collapsed-skip-count", Gate.Zero, () => list.Take(2).Skip(5).Count()),
        new("hundred-list-window-toarray", Gate.NoMore, Elements: () => hundredList.Skip(10).Take(80).ToArray()),
        new("hundred-list-window-tolist", Gate.NoMore, Items: () => hundredList.Skip(10).Take(80).ToList()),
        new("hundred-list-window-sum", Gate.Zero, () => hundredList.Skip(10).Take(80).Sum()),
        GenericCount(data),
        GenericFirst(list),
    ];

    private static Scenario GenericCount<T>(T[] a) =>
        new("generic-window-count", Gate.Zero, () => a.Skip(2).Take(5).Count());

    private static Scenario GenericFirst<T>(List<T> a) =>
        new("generic-list-window-first", Gate.Zero, () => a.Skip(2).First() is null ? 0 : 1);
}
