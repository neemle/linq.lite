// Where after Skip and Take: the enumerable where over a window, one scenario per loop form and per root, over a select
// window, nested, after a dead Skip over a list select, collapsed, generic, and the collections at two sizes.
static class FilteredWindows
{
    public static Scenario[] All(int[] data, List<int> list, int[] hundred, List<int> hundredList) =>
    [
        new("window-where-count", Gate.Zero, () => data.Skip(2).Where(x => x > 3).Count()),
        new("window-where-any", Gate.Zero, () => data.Skip(2).Take(5).Where(x => x > 8).Any() ? 1 : 0),
        new("window-where-first", Gate.Zero, () => data.Skip(2).Take(5).Where(x => x > 4).First()),
        new("window-where-last", Gate.Zero, () => data.Skip(2).Take(5).Where(x => x > 3).Last()),
        new("window-where-single-or-default", Gate.Zero, () => data.Skip(2).Take(5).Where(x => x > 40)
            .SingleOrDefault()),
        new("window-where-elementat", Gate.Zero, () => data.Skip(2).Take(5).Where(x => x > 3).ElementAt(1)),
        new("window-where-contains", Gate.Zero, () => data.Skip(2).Take(5).Where(x => x > 3).Contains(9) ? 1 : 0),
        new("window-where-aggregate", Gate.Zero, () => data.Skip(2).Take(5).Where(x => x > 3)
            .Aggregate((t, x) => t * 31 + x)),
        new("window-where-toarray", Gate.NoMore, Elements: () => data.Skip(2).Take(5).Where(x => x > 3).ToArray()),
        new("window-where-tolist", Gate.NoMore, Items: () => data.Skip(2).Take(5).Where(x => x > 3).ToList(),
            Capacity: false),
        new("window-where-nested-sum", Gate.Zero, () => data.Skip(1).Where(x => x > 1).Select(x => x + 1)
            .Where(x => x < 9).Select(x => x * 2).Sum()),
        new("select-window-where-sum", Gate.Zero, () => data.Select(x => x + 1).Skip(2).Take(5).Where(x => x > 3)
            .Sum()),
        new("window-collapsed-where-count", Gate.Zero, () => data.Take(2).Skip(5).Where(x => x > 3).Count()),
        new("hundred-window-where-toarray", Gate.NoMore, Elements: () => hundred.Skip(10).Take(80)
            .Where(x => x % 2 == 0).ToArray()),
        new("list-window-where-sum", Gate.Zero, () => list.Skip(2).Take(5).Where(x => x > 3).Sum()),
        new("list-window-where-first", Gate.Zero, () => list.Skip(2).Where(x => x > 4).First()),
        new("list-window-where-toarray", Gate.NoMore, Elements: () => list.Skip(2).Take(5).Where(x => x > 3)
            .ToArray()),
        new("list-select-window-where-count", Gate.Zero, () => list.Select(x => x + 1).Skip(2).Where(x => x > 3)
            .Count()),
        new("list-select-dead-skip-where-sum", Gate.Zero, () => list.Select(x => x + 1).Skip(0).Where(x => x > 3)
            .Sum()),
        new("list-select-dead-skip-where-tolist", Gate.NoMore, Items: () => list.Select(x => x + 1).Skip(-1)
            .Where(x => x > 3).Select(x => x * 2).ToList()),
        new("hundred-list-window-where-tolist", Gate.NoMore, Items: () => hundredList.Skip(10).Take(80)
            .Where(x => x % 2 == 0).ToList(), Capacity: false),
        GenericCount(data),
        GenericFirst(list),
    ];

    private static Scenario GenericCount<T>(T[] a) =>
        new("generic-window-where-count", Gate.Zero, () => a.Skip(2).Take(5).Where(x => x != null).Count());

    private static Scenario GenericFirst<T>(List<T> a) =>
        new("generic-list-window-where-first", Gate.Zero, () => a.Skip(2).Where(x => x != null).First() is null
            ? 0 : 1);
}
