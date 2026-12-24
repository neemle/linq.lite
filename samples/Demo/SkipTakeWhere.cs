// Skip and Take after Where: bounded, unbounded, dead, collapsed, and a Where or a Select over them.
static class SkipTakeWhere
{
    public static Scenario[] All(int[] data, List<int> list, int[] hundred, List<int> hundredList) =>
    [
        new("where-skip-count", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Count()),
        new("where-take-any", Gate.Zero, () => data.Where(x => x > 2).Take(3).Any() ? 1 : 0),
        new("where-take-count", Gate.Zero, () => data.Where(x => x > 2).Take(3).Count()),
        new("where-skip-take-first", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).First()),
        new("where-skip-take-first-or-default", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .FirstOrDefault()),
        new("where-skip-take-last", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Last()),
        new("where-skip-take-last-or-default", Gate.Zero, () => data.Where(x => x > 2).Skip(20).Take(3)
            .LastOrDefault()),
        new("where-dead-skip-last", Gate.Zero, () => data.Where(x => x > 2).Skip(0).Last()),
        new("where-skip-last", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Last()),
        new("where-skip-take-elementat", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .ElementAtOrDefault(1)),
        new("where-skip-take-firstp", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).First(x => x > 4)),
        new("where-skip-take-lastp", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Last(x => x < 9)),
        new("where-skip-take-singlep", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Single(x => x > 5)),
        new("where-skip-elementat", Gate.Zero, () => data.Where(x => x > 2).Skip(1).ElementAt(2)),
        new("where-skip-take-contains", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Contains(9) ? 1 : 0),
        new("where-skip-take-sum", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Sum()),
        new("where-skip-take-min", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Min()),
        new("where-skip-take-max", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Max()),
        new("where-skip-take-aggregate", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Aggregate((t, x) => t * 31 + x)),
        new("where-skip-take-aggregate-seed", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Aggregate(100, (t, x) => t * 31 + x)),
        new("where-skip-take-aggregate-selector", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Aggregate(100, (t, x) => t * 31 + x, t => t + 1)),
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
        new("where-page-select-any", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Select(x => x * 2)
            .Any() ? 1 : 0),
        new("where-page-select-first", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Select(x => x * 2)
            .First()),
        new("where-page-select-firstordefault", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).FirstOrDefault()),
        new("where-page-select-elementat", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).ElementAt(1)),
        new("where-page-select-elementatordefault", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).ElementAtOrDefault(3)),
        new("where-page-select-last", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Select(x => x * 2)
            .Last()),
        new("list-where-page-select-lastordefault", Gate.Zero, () => list.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).LastOrDefault()),
        new("where-page-select-contains", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).Contains(18) ? 1 : 0),
        new("where-page-select-min", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Select(x => x * 2)
            .Min()),
        new("where-page-select-max", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Select(x => x * 2)
            .Max()),
        new("where-page-select-aggregate", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).Aggregate((t, x) => t * 31 + x)),
        new("where-page-select-aggregate-seed", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).Aggregate(100, (t, x) => t * 31 + x)),
        new("where-page-select-aggregate-selector", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).Aggregate(100, (t, x) => t * 31 + x, t => t + 1)),
        new("where-page-select-firstp", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Select(x => x * 2)
            .First(x => x > 8)),
        new("where-page-select-lastp", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3).Select(x => x * 2)
            .Last(x => x < 18)),
        new("where-page-select-singlep", Gate.Zero, () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).Single(x => x > 10)),
        new("list-where-skip-select-count", Gate.Zero, () => list.Where(x => x > 2).Skip(1).Select(x => x * 2)
            .Count()),
        new("where-skip-select-take-toarray", Gate.NoMore, Elements: () => data.Where(x => x > 2).Skip(1)
            .Select(x => x * 2).Take(3).ToArray()),
        new("list-where-dead-skip-select-skip-first", Gate.Zero, () => list.Where(x => x > 2).Skip(0)
            .Select(x => x * 2).Skip(3).First()),
        new("where-page-select-tolist", Gate.NoMore, Items: () => data.Where(x => x > 2).Skip(1).Take(3)
            .Select(x => x * 2).ToList(), Capacity: false),
        new("hundred-where-page-select-tolist", Gate.NoMore, Items: () => hundred.Where(x => x % 2 == 0).Skip(10)
            .Take(20).Select(x => x * 2).ToList(), Capacity: false),
        GenericCount(data),
    ];

    private static Scenario GenericCount<T>(T[] a) =>
        new("generic-where-skip-take-count", Gate.Zero, () => a.Where(x => x != null).Skip(1).Take(3).Count());
}
