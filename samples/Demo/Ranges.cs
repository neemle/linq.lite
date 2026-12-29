// Take over a range: from the start, which is a window, and from the end, which reads the count when it is enumerated.
static class Ranges
{
    public static Scenario[] All(int[] data, List<int> list, int[] hundred, List<int> hundredList) =>
    [
        new("range-count", Gate.Zero, () => data.Take(2..7).Count()),
        new("range-sum", Gate.Zero, () => data.Take(2..7).Sum()),
        new("range-last", Gate.Zero, () => data.Take(2..7).Last()),
        new("range-toarray", Gate.NoMore, Elements: () => data.Take(2..7).ToArray()),
        new("range-end-count", Gate.Zero, () => data.Take(1..^1).Count()),
        new("range-end-sum", Gate.Zero, () => data.Take(^4..).Sum()),
        new("range-end-first", Gate.Zero, () => data.Take(^4..^1).First()),
        new("range-end-last", Gate.Zero, () => data.Take(..^3).Last()),
        new("range-end-where-count", Gate.Zero, () => data.Take(1..^1).Where(x => x > 3).Count()),
        new("range-end-select-sum", Gate.Zero, () => data.Take(^4..).Select(x => x + 1).Sum()),
        new("range-end-tolist", Gate.NoMore, Items: () => data.Take(^4..).ToList()),
        new("range-end-toarray", Gate.NoMore, Elements: () => data.Take(^4..).ToArray()),
        new("range-end-empty-count", Gate.Zero, () => data.Take(^0..).Count()),
        new("select-range-end-sum", Gate.Zero, () => data.Select(x => x + 1).Take(^4..).Sum()),
        new("window-range-end-sum", Gate.Zero, () => data.Skip(2).Take(..^2).Sum()),
        new("hundred-range-end-sum", Gate.Zero, () => hundred.Take(10..^10).Sum()),
        new("hundred-range-end-toarray", Gate.NoMore, Elements: () => hundred.Take(^5..).ToArray()),
        new("list-range-sum", Gate.Zero, () => list.Take(2..7).Sum()),
        new("list-range-end-count", Gate.Zero, () => list.Take(1..^1).Count()),
        new("list-range-end-sum", Gate.Zero, () => list.Take(^4..).Sum()),
        new("list-range-end-where-count", Gate.Zero, () => list.Take(1..^1).Where(x => x > 3).Count()),
        new("list-range-end-tolist", Gate.NoMore, Items: () => list.Take(^4..).ToList()),
        new("list-select-range-end-first", Gate.Zero, () => list.Select(x => x + 1).Take(^4..).First()),
        new("hundred-list-range-end-sum", Gate.Zero, () => hundredList.Take(10..^10).Sum()),
        new("where-range-end-sum", Gate.Zero, () => data.Where(x => x > 2).Take(^3..).Sum()),
        new("where-range-but-last-sum", Gate.Zero, () => data.Where(x => x > 2).Take(..^3).Sum()),
        new("where-range-middle-count", Gate.Zero, () => data.Where(x => x > 2).Take(1..^1).Count()),
        new("where-range-end-last", Gate.Zero, () => data.Where(x => x > 2).Take(1..^1).Last()),
        new("where-range-end-toarray", Gate.NoMore, Elements: () => data.Where(x => x > 2).Take(^3..).ToArray()),
        new("range-end-range-end-sum", Gate.Zero, () => data.Take(1..^1).Take(^3..).Sum()),
        new("range-end-skip-sum", Gate.Zero, () => data.Take(1..^1).Skip(2).Sum()),
        new("list-where-range-end-sum", Gate.Zero, () => list.Where(x => x > 2).Take(^3..).Sum()),
        new("list-where-range-but-last-sum", Gate.Zero, () => list.Where(x => x > 2).Take(..^3).Sum()),
        new("list-where-range-middle-count", Gate.Zero, () => list.Where(x => x > 2).Take(1..^1).Count()),
        new("list-where-range-end-last", Gate.Zero, () => list.Where(x => x > 2).Take(1..^1).Last()),
        new("list-where-range-end-toarray", Gate.NoMore, Elements: () => list.Where(x => x > 2).Take(^3..).ToArray()),
        new("list-range-end-range-end-sum", Gate.Zero, () => list.Take(1..^1).Take(^3..).Sum()),
        new("list-range-end-skip-sum", Gate.Zero, () => list.Take(1..^1).Skip(2).Sum()),
        new("hundred-where-range-end-sum", Gate.Zero, () => hundred.Where(x => x % 2 == 0).Take(^10..).Sum()),
        new("hundred-where-range-but-last-sum", Gate.Zero, () => hundred.Where(x => x % 2 == 0).Take(..^10).Sum()),
        new("hundred-list-where-range-end-sum", Gate.Zero, () => hundredList.Where(x => x % 2 == 0).Take(^10..).Sum()),
        new("hundred-list-where-range-but-last-sum", Gate.Zero,
            () => hundredList.Where(x => x % 2 == 0).Take(..^10).Sum()),
        .. Concatenated(new HashSet<int>(data), new Queue<int>(data)),
    ];

    // A generated range or repeat with a collection that is neither an array nor a list.
    private static Scenario[] Concatenated(HashSet<int> set, Queue<int> queue) =>
    [
        new("range-concat-set-tolist", Gate.NoMore, Items: () => Enumerable.Range(0, 3).Concat(set).ToList()),
        new("repeat-concat-queue-tolist", Gate.NoMore, Items: () => Enumerable.Repeat(7, 2).Concat(queue).ToList()),
    ];
}
