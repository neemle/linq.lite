// The index overloads of Where and Select: each indexed link counts the elements that reach it.
static class IndexChains
{
    public static Scenario[] All(int[] data, List<int> list, int[] hundred, List<int> hundredList) =>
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
    ];
}
