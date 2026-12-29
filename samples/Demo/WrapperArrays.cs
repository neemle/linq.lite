// ToArray over Append, Prepend and Concat, on a bare array and list.
static class WrapperArrays
{
    public static Scenario[] All(int[] data, List<int> list, Func<int, bool> big, Func<int, int> twice) =>
        [.. Arrays(data, [8, 9], [8, 9], big, twice), .. Lists(list, [8, 9], [8, 9], big, twice)];

    private static Scenario[] Arrays(
        int[] data, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("append-toarray", Gate.NoMore, Elements: () =>
            data.Append(8).ToArray()),
        new("prepend-toarray", Gate.NoMore, Elements: () =>
            data.Prepend(8).ToArray()),
        new("concat-toarray", Gate.NoMore, Elements: () =>
            data.Concat(tail).ToArray()),
        new("where-append-toarray", Gate.NoMore, Elements: () =>
            data.Where(big).Append(8).ToArray()),
        new("select-concat-toarray", Gate.NoMore, Elements: () =>
            data.Select(twice).Concat(tailList).ToArray()),
    ];

    private static Scenario[] Lists(
        List<int> list, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("list-append-toarray", Gate.NoMore, Elements: () =>
            list.Append(8).ToArray()),
        new("list-prepend-toarray", Gate.NoMore, Elements: () =>
            list.Prepend(8).ToArray()),
        new("list-concat-toarray", Gate.NoMore, Elements: () =>
            list.Concat(tailList).ToArray()),
        new("list-where-append-toarray", Gate.NoMore, Elements: () =>
            list.Where(big).Append(8).ToArray()),
        new("list-select-concat-toarray", Gate.NoMore, Elements: () =>
            list.Select(twice).Concat(tail).ToArray()),
    ];
}
