// Append, Prepend and Concat over each other, on a bare array and list.
static class Mixes
{
    public static Scenario[] All(int[] data, List<int> list, int[] tail, List<int> tailList) =>
        [.. Arrays(data, tail, tailList), .. Lists(list, tail, tailList)];

    private static Scenario[] Arrays(int[] data, int[] tail, List<int> tailList) =>
    [
        new("mix-count", Gate.Zero, () =>
            data.Concat(tail).Append(1).Concat(tailList).Prepend(7).Count()),
        new("mix-sum", Gate.Zero, () =>
            data.Concat(tail).Append(1).Concat(tailList).Prepend(7).Sum()),
        new("mix-tolist", Gate.NoMore, Items: () =>
            data.Concat(tail).Append(1).Concat(tailList).Prepend(7).ToList(), Capacity: false),
        new("deep-mix-count", Gate.Zero, () =>
            data.Prepend(6).Append(1).Concat(tail).Concat(tailList).Append(2).Prepend(7).Count()),
        new("deep-mix-sum", Gate.Zero, () =>
            data.Prepend(6).Append(1).Concat(tail).Concat(tailList).Append(2).Prepend(7).Sum()),
        new("deep-mix-tolist", Gate.NoMore, Items: () =>
            data.Prepend(6).Append(1).Concat(tail).Concat(tailList).Append(2).Prepend(7).ToList(), Capacity: false),
    ];

    private static Scenario[] Lists(List<int> list, int[] tail, List<int> tailList) =>
    [
        new("list-mix-count", Gate.Zero, () =>
            list.Concat(tailList).Append(1).Concat(tail).Prepend(7).Count()),
        new("list-mix-sum", Gate.Zero, () =>
            list.Concat(tailList).Append(1).Concat(tail).Prepend(7).Sum()),
        new("list-mix-tolist", Gate.NoMore, Items: () =>
            list.Concat(tailList).Append(1).Concat(tail).Prepend(7).ToList(), Capacity: false),
        new("list-deep-mix-count", Gate.Zero, () =>
            list.Prepend(6).Append(1).Concat(tailList).Concat(tail).Append(2).Prepend(7).Count()),
        new("list-deep-mix-sum", Gate.Zero, () =>
            list.Prepend(6).Append(1).Concat(tailList).Concat(tail).Append(2).Prepend(7).Sum()),
        new("list-deep-mix-tolist", Gate.NoMore, Items: () =>
            list.Prepend(6).Append(1).Concat(tailList).Concat(tail).Append(2).Prepend(7).ToList(), Capacity: false),
    ];
}
