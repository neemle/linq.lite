// Any, First and Last over Append, Prepend and Concat, on a bare array and list.
static class WrapperEnds
{
    public static Scenario[] All(int[] data, List<int> list, Func<int, bool> big, Func<int, int> twice) =>
        [.. Arrays(data, [8, 9], [8, 9], big, twice), .. Lists(list, [8, 9], [8, 9], big, twice)];

    private static Scenario[] Arrays(
        int[] data, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("append-any", Gate.Zero, () =>
            data.Append(8).Any() ? 1 : 0),
        new("append-first", Gate.Zero, () =>
            data.Append(8).First()),
        new("append-last", Gate.Zero, () =>
            data.Append(8).Last()),
        new("prepend-any", Gate.Zero, () =>
            data.Prepend(8).Any() ? 1 : 0),
        new("prepend-first", Gate.Zero, () =>
            data.Prepend(8).First()),
        new("prepend-last", Gate.Zero, () =>
            data.Prepend(8).Last()),
        new("concat-any", Gate.Zero, () =>
            data.Concat(tail).Any() ? 1 : 0),
        new("concat-first", Gate.Zero, () =>
            data.Concat(tail).First()),
        new("concat-last", Gate.Zero, () =>
            data.Concat(tail).Last()),
        new("where-append-any", Gate.Zero, () =>
            data.Where(big).Append(8).Any() ? 1 : 0),
        new("where-append-first", Gate.Zero, () =>
            data.Where(big).Append(8).First()),
        new("where-append-last", Gate.Zero, () =>
            data.Where(big).Append(8).Last()),
        new("select-concat-any", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Any() ? 1 : 0),
        new("select-concat-first", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).First()),
        new("select-concat-last", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Last()),
    ];

    private static Scenario[] Lists(
        List<int> list, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("list-append-any", Gate.Zero, () =>
            list.Append(8).Any() ? 1 : 0),
        new("list-append-first", Gate.Zero, () =>
            list.Append(8).First()),
        new("list-append-last", Gate.Zero, () =>
            list.Append(8).Last()),
        new("list-prepend-any", Gate.Zero, () =>
            list.Prepend(8).Any() ? 1 : 0),
        new("list-prepend-first", Gate.Zero, () =>
            list.Prepend(8).First()),
        new("list-prepend-last", Gate.Zero, () =>
            list.Prepend(8).Last()),
        new("list-concat-any", Gate.Zero, () =>
            list.Concat(tailList).Any() ? 1 : 0),
        new("list-concat-first", Gate.Zero, () =>
            list.Concat(tailList).First()),
        new("list-concat-last", Gate.Zero, () =>
            list.Concat(tailList).Last()),
        new("list-where-append-any", Gate.Zero, () =>
            list.Where(big).Append(8).Any() ? 1 : 0),
        new("list-where-append-first", Gate.Zero, () =>
            list.Where(big).Append(8).First()),
        new("list-where-append-last", Gate.Zero, () =>
            list.Where(big).Append(8).Last()),
        new("list-select-concat-any", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Any() ? 1 : 0),
        new("list-select-concat-first", Gate.Zero, () =>
            list.Select(twice).Concat(tail).First()),
        new("list-select-concat-last", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Last()),
    ];
}
