// Skip and Take after Where and after Where with Select: bounded, unbounded, dead, collapsed, and a Where over them.
static class SkipTakeWhere
{
    public static Scenario[] All(int[] data, List<int> list, int[] hundred, List<int> hundredList) =>
    [
        new("where-skip-count", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Count()),
        new("where-take-any", Gate.Zero, () => data.Where(x => x > 2).Take(3).Any() ? 1 : 0),
        new("where-take-count", Gate.Zero, () => data.Where(x => x > 2).Take(3).Count()),
        new("where-skip-take-first", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).First()),
        new("where-skip-take-last", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Last()),
        new("where-skip-take-elementat", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .ElementAtOrDefault(1)),
        new("where-skip-take-sum", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Sum()),
        new("where-skip-take-where-count", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(4).Where(x => x > 4)
            .Count()),
        new("where-take-zero-count", Gate.Zero, () => data.Where(x => x > 2).Take(0).Count()),
        new("where-skip-zero-sum", Gate.Zero, () => data.Where(x => x > 2).Skip(0).Sum()),
        new("where-select-skip-take-toarray", Gate.NoMore, Elements: () => data.Where(x => x > 2)
            .Select(x => x * 2).Skip(1).Take(3).ToArray()),
        new("list-where-skip-take-sum", Gate.Zero, () => list.Where(x => x > 2).Skip(1).Take(3).Sum()),
        new("list-where-skip-first", Gate.Zero, () => list.Where(x => x > 2).Skip(2).First()),
        new("list-where-take-count", Gate.Zero, () => list.Where(x => x > 2).Take(3).Count()),
        new("list-where-skip-tolist", Gate.NoMore, Items: () => list.Where(x => x > 2).Skip(2).ToList(),
            Capacity: false),
        new("list-where-select-skip-take-first", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2)
            .Skip(1).Take(3).First()),
        new("hundred-where-skip-take-tolist", Gate.NoMore, Items: () => hundred.Where(x => x % 2 == 0).Skip(10)
            .Take(20).ToList(), Capacity: false),
        new("hundred-list-where-skip-take-toarray", Gate.NoMore, Elements: () => hundredList.Where(x => x % 2 == 0)
            .Skip(10).Take(20).ToArray()),
        new("where-page-where-page-sum", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Where(x => x > 3)
            .Take(3).Sum()),
        new("list-select-dead-skip-where-page-sum", Gate.Zero, () => list.Select(x => x + 1).Skip(0)
            .Where(x => x > 4).Take(3).Sum()),
        GenericCount(data),
    ];

    private static Scenario GenericCount<T>(T[] a) =>
        new("generic-where-skip-take-count", Gate.Zero, () => a.Where(x => x != null).Skip(1).Take(3).Count());
}
