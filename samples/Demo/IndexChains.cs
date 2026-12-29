// The index overloads of Where and Select, and a Select after an index link.
static class IndexChains
{
    public static Scenario[] All(
        int[] data, List<int> list, int[] hundred, List<int> hundredList, List<int> noneList) =>
    [
        new("indexed-where-count", Gate.Zero, () => data.Where((x, i) => x > i).Count()),
        new("indexed-select-sum", Gate.Zero, () => data.Select((x, i) => x * i).Sum()),
        new("where-indexed-select-first", Gate.Zero, () => data.Where(x => x > 2).Select((x, i) => x + i).First()),
        new("indexed-where-where-last", Gate.Zero, () => data.Where((x, i) => i % 2 == 0).Where(x => x > 3).Last()),
        new("indexed-select-where-select-sum", Gate.Zero, () => data.Select((x, i) => x + i).Where(x => x > 6)
            .Select(x => x * 2).Sum()),
        new("indexed-select-select-elementat", Gate.Zero, () => data.Select((x, i) => x + i).Select((x, i) => x * i)
            .ElementAt(3)),
        new("indexed-select-contains", Gate.Zero, () => data.Select((x, i) => x + i).Contains(14) ? 1 : 0),
        new("indexed-select-tolist", Gate.NoMore, Items: () => data.Select((x, i) => x + i).ToList()),
        new("indexed-where-toarray", Gate.NoMore, Elements: () => data.Where((x, i) => x > i).ToArray()),
        new("list-indexed-where-count", Gate.Zero, () => list.Where((x, i) => x > i).Count()),
        new("list-indexed-select-sum", Gate.Zero, () => list.Select((x, i) => x * i).Sum()),
        new("list-indexed-where-where-max", Gate.Zero, () => list.Where((x, i) => x > 2).Where((x, i) => i > 0)
            .Max()),
        new("list-indexed-select-tolist", Gate.NoMore, Items: () => list.Select((x, i) => x - i).ToList()),
        new("hundred-indexed-where-tolist", Gate.NoMore, Items: () => hundred.Where((x, i) => i % 10 == 0).ToList()),
        new("hundred-list-indexed-select-toarray", Gate.NoMore, Elements: () => hundredList.Select((x, i) => x + i)
            .Where(x => x < 10).ToArray()),
        .. SelectAfter(data, list, noneList),
        new("page-indexed-select-sum", Gate.Zero, () => data.Skip(2).Take(5).Select((x, i) => x + i).Sum()),
        new("append-indexed-select-tolist", Gate.NoMore, Items: () => data.Append(7).Select((x, i) => x - i)
            .ToList()),
        new("indexed-where-append-tolist", Gate.NoMore, Items: () => data.Where((x, i) => x > i).Append(7).ToList()),
        new("list-indexed-where-concat-count", Gate.Zero, () => list.Where((x, i) => x > i).Concat(data).Count()),
        .. CountAfter(data, list),
    ];

    private static Scenario[] CountAfter(int[] data, List<int> list) =>
    [
        new("indexed-where-page-sum", Gate.Zero, () => data.Where((x, i) => x > i).Skip(1).Take(2).Sum()),
        new("indexed-select-skip-first", Gate.Zero, () => data.Select((x, i) => x + i).Skip(3).First()),
        new("indexed-select-skip-count", Gate.Zero, () => data.Select((x, i) => x + i).Skip(3).Count()),
        new("indexed-select-page-select-last", Gate.Zero, () => data.Select((x, i) => x + i).Skip(2).Take(4)
            .Select(x => x * 2).Last()),
        new("indexed-select-dead-skip-select-skip-elementat", Gate.Zero, () => data.Select((x, i) => x + i).Skip(0)
            .Select(x => x * 2).Skip(2).ElementAt(1)),
        new("indexed-select-select-page-tolist", Gate.NoMore, Items: () => data.Select((x, i) => x + i)
            .Select(x => x * 2).Skip(1).Take(3).ToList()),
        new("list-indexed-where-skip-any", Gate.Zero, () => list.Where((x, i) => x > i).Skip(3).Any() ? 1 : 0),
        new("list-indexed-select-page-where-max", Gate.Zero, () => list.Select((x, i) => x + i).Skip(1).Take(5)
            .Where(x => x % 2 == 0).Max()),
        new("list-indexed-select-select-skip-first", Gate.Zero, () => list.Select((x, i) => x + i)
            .Select(x => x * 2).Skip(5).First()),
        new("list-indexed-where-take-toarray", Gate.NoMore, Elements: () => list.Where((x, i) => x > i).Take(2)
            .ToArray()),
    ];

    private static Scenario[] SelectAfter(int[] data, List<int> list, List<int> noneList) =>
    [
        new("indexed-select-then-select-count", Gate.Zero, () => data.Select((x, i) => x + i).Select(x => x * 2)
            .Count()),
        new("indexed-select-then-select-select-sum", Gate.Zero, () => data.Select((x, i) => x + i)
            .Select(x => x * 2).Select(x => x + 1).Sum()),
        new("indexed-select-then-select-any", Gate.Zero, () => data.Select((x, i) => x + i).Select(x => x * 2)
            .Any() ? 1 : 0),
        new("indexed-select-then-select-first", Gate.Zero, () => data.Select((x, i) => x + i).Select(x => x * 2)
            .First()),
        new("indexed-select-then-select-last", Gate.Zero, () => data.Select((x, i) => x + i).Select(x => x * 2)
            .Last()),
        new("indexed-select-then-select-elementat", Gate.Zero, () => data.Select((x, i) => x + i)
            .Select(x => x * 2).ElementAt(3)),
        new("indexed-select-then-select-tolist", Gate.NoMore, Items: () => data.Select((x, i) => x + i)
            .Select(x => x * 2).ToList()),
        new("indexed-select-then-select-toarray", Gate.NoMore, Elements: () => data.Select((x, i) => x + i)
            .Select(x => x * 2).ToArray()),
        new("indexed-select-then-select-where-sum", Gate.Zero, () => data.Select((x, i) => x + i)
            .Select(x => x * 2).Where(x => x > 10).Sum()),
        new("indexed-select-then-select-indexed-select-last", Gate.Zero, () => data.Select((x, i) => x + i)
            .Select(x => x * 2).Select((x, i) => x - i).Last()),
        new("list-indexed-where-select-count", Gate.Zero, () => list.Where((x, i) => x > i).Select(x => x * 2)
            .Count()),
        new("list-indexed-where-select-first", Gate.Zero, () => list.Where((x, i) => x > i).Select(x => x * 2)
            .First()),
        new("list-indexed-where-select-last", Gate.Zero, () => list.Where((x, i) => x > i).Select(x => x * 2)
            .Last()),
        new("list-indexed-where-select-elementat", Gate.Zero, () => list.Where((x, i) => x > i).Select(x => x * 2)
            .ElementAt(2)),
        new("list-indexed-where-select-tolist", Gate.NoMore, Items: () => list.Where((x, i) => x > i)
            .Select(x => x * 2).ToList()),
        new("list-indexed-where-select-toarray", Gate.NoMore, Elements: () => list.Where((x, i) => x > i)
            .Select(x => x * 2).ToArray()),
        new("list-empty-indexed-where-select-count", Gate.Zero, () => noneList.Where((x, i) => x > i)
            .Select(x => x * 2).Count()),
        new("list-empty-indexed-where-select-fod", Gate.Zero, () => noneList.Where((x, i) => x > i)
            .Select(x => x * 2).FirstOrDefault()),
        new("list-empty-indexed-where-select-tolist", Gate.NoMore, Items: () => noneList.Where((x, i) => x > i)
            .Select(x => x * 2).ToList()),
        new("list-empty-indexed-select-sum", Gate.Zero, () => noneList.Select((x, i) => x * i).Sum()),
        new("list-empty-indexed-where-select-eaod", Gate.Zero, () => noneList.Where((x, i) => x > i)
            .Select(x => x * 2).ElementAtOrDefault(2)),
        new("list-empty-indexed-where-select-lod", Gate.Zero, () => noneList.Where((x, i) => x > i)
            .Select(x => x * 2).LastOrDefault()),
        new("list-indexed-select-then-select-select-sum", Gate.Zero, () => list.Select((x, i) => x + i)
            .Select(x => x * 2).Select(x => x + 1).Sum()),
        new("list-indexed-select-then-select-where-sum", Gate.Zero, () => list.Select((x, i) => x + i)
            .Select(x => x * 2).Where(x => x > 10).Sum()),
        new("list-indexed-select-then-select-indexed-select-last", Gate.Zero, () => list.Select((x, i) => x + i)
            .Select(x => x * 2).Select((x, i) => x - i).Last()),
    ];
}
