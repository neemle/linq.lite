// Append and Prepend after Where and Select, on a bare array and list.
static class WrappedIterators
{
    public static Scenario[] All(int[] data, List<int> list, Func<int, bool> big, Func<int, int> twice) =>
        [.. Arrays(data, big, twice), .. Lists(list, big, twice)];

    private static Scenario[] Arrays(int[] data, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("where-append-count", Gate.Zero, () =>
            data.Where(big).Append(8).Count()),
        new("where-append-sum", Gate.Zero, () =>
            data.Where(big).Append(8).Sum()),
        new("where-append-tolist", Gate.NoMore, Items: () =>
            data.Where(big).Append(8).ToList(), Capacity: false),
        new("select-prepend-count", Gate.Zero, () =>
            data.Select(twice).Prepend(8).Count()),
        new("select-prepend-sum", Gate.Zero, () =>
            data.Select(twice).Prepend(8).Sum()),
        new("select-prepend-tolist", Gate.NoMore, Items: () =>
            data.Select(twice).Prepend(8).ToList(), Capacity: false),
        new("where-select-append-prepend-count", Gate.Zero, () =>
            data.Where(big).Select(twice).Append(8).Prepend(7).Count()),
        new("where-select-append-prepend-sum", Gate.Zero, () =>
            data.Where(big).Select(twice).Append(8).Prepend(7).Sum()),
        new("where-select-append-prepend-tolist", Gate.NoMore, Items: () =>
            data.Where(big).Select(twice).Append(8).Prepend(7).ToList(), Capacity: false),
    ];

    private static Scenario[] Lists(List<int> list, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("list-where-append-count", Gate.Zero, () =>
            list.Where(big).Append(8).Count()),
        new("list-where-append-sum", Gate.Zero, () =>
            list.Where(big).Append(8).Sum()),
        new("list-where-append-tolist", Gate.NoMore, Items: () =>
            list.Where(big).Append(8).ToList(), Capacity: false),
        new("list-select-prepend-count", Gate.Zero, () =>
            list.Select(twice).Prepend(8).Count()),
        new("list-select-prepend-sum", Gate.Zero, () =>
            list.Select(twice).Prepend(8).Sum()),
        new("list-select-prepend-tolist", Gate.NoMore, Items: () =>
            list.Select(twice).Prepend(8).ToList(), Capacity: false),
        new("list-where-select-append-prepend-count", Gate.Zero, () =>
            list.Where(big).Select(twice).Append(8).Prepend(7).Count()),
        new("list-where-select-append-prepend-sum", Gate.Zero, () =>
            list.Where(big).Select(twice).Append(8).Prepend(7).Sum()),
        new("list-where-select-append-prepend-tolist", Gate.NoMore, Items: () =>
            list.Where(big).Select(twice).Append(8).Prepend(7).ToList(), Capacity: false),
    ];
}
