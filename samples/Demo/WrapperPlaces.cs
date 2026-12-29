// ElementAt and Contains over Append, Prepend and Concat, on a bare array and list.
static class WrapperPlaces
{
    public static Scenario[] All(int[] data, List<int> list, Func<int, bool> big, Func<int, int> twice) =>
        [.. Arrays(data, [8, 9], [8, 9], big, twice), .. Lists(list, [8, 9], [8, 9], big, twice)];

    private static Scenario[] Arrays(
        int[] data, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("append-element-at", Gate.Zero, () =>
            data.Append(8).ElementAt(5)),
        new("append-element-at-or-default", Gate.Zero, () =>
            data.Append(8).ElementAtOrDefault(99)),
        new("append-contains", Gate.Zero, () =>
            data.Append(8).Contains(9) ? 1 : 0),
        new("prepend-element-at", Gate.Zero, () =>
            data.Prepend(8).ElementAt(5)),
        new("prepend-element-at-or-default", Gate.Zero, () =>
            data.Prepend(8).ElementAtOrDefault(99)),
        new("prepend-contains", Gate.Zero, () =>
            data.Prepend(8).Contains(9) ? 1 : 0),
        new("concat-element-at", Gate.Zero, () =>
            data.Concat(tail).ElementAt(5)),
        new("concat-element-at-or-default", Gate.Zero, () =>
            data.Concat(tail).ElementAtOrDefault(99)),
        new("concat-contains", Gate.Zero, () =>
            data.Concat(tail).Contains(9) ? 1 : 0),
        new("where-append-element-at", Gate.Zero, () =>
            data.Where(big).Append(8).ElementAt(5)),
        new("where-append-element-at-or-default", Gate.Zero, () =>
            data.Where(big).Append(8).ElementAtOrDefault(99)),
        new("where-append-contains", Gate.Zero, () =>
            data.Where(big).Append(8).Contains(9) ? 1 : 0),
        new("select-concat-element-at", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).ElementAt(5)),
        new("select-concat-element-at-or-default", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).ElementAtOrDefault(99)),
        new("select-concat-contains", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Contains(9) ? 1 : 0),
    ];

    private static Scenario[] Lists(
        List<int> list, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("list-append-element-at", Gate.Zero, () =>
            list.Append(8).ElementAt(5)),
        new("list-append-element-at-or-default", Gate.Zero, () =>
            list.Append(8).ElementAtOrDefault(99)),
        new("list-append-contains", Gate.Zero, () =>
            list.Append(8).Contains(9) ? 1 : 0),
        new("list-prepend-element-at", Gate.Zero, () =>
            list.Prepend(8).ElementAt(5)),
        new("list-prepend-element-at-or-default", Gate.Zero, () =>
            list.Prepend(8).ElementAtOrDefault(99)),
        new("list-prepend-contains", Gate.Zero, () =>
            list.Prepend(8).Contains(9) ? 1 : 0),
        new("list-concat-element-at", Gate.Zero, () =>
            list.Concat(tailList).ElementAt(5)),
        new("list-concat-element-at-or-default", Gate.Zero, () =>
            list.Concat(tailList).ElementAtOrDefault(99)),
        new("list-concat-contains", Gate.Zero, () =>
            list.Concat(tailList).Contains(9) ? 1 : 0),
        new("list-where-append-element-at", Gate.Zero, () =>
            list.Where(big).Append(8).ElementAt(5)),
        new("list-where-append-element-at-or-default", Gate.Zero, () =>
            list.Where(big).Append(8).ElementAtOrDefault(99)),
        new("list-where-append-contains", Gate.Zero, () =>
            list.Where(big).Append(8).Contains(9) ? 1 : 0),
        new("list-select-concat-element-at", Gate.Zero, () =>
            list.Select(twice).Concat(tail).ElementAt(5)),
        new("list-select-concat-element-at-or-default", Gate.Zero, () =>
            list.Select(twice).Concat(tail).ElementAtOrDefault(99)),
        new("list-select-concat-contains", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Contains(9) ? 1 : 0),
    ];
}
