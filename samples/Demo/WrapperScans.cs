// The enumerating terminals over Append, Prepend and Concat, on a bare array and list.
static class WrapperScans
{
    public static Scenario[] All(int[] data, List<int> list, Func<int, bool> big, Func<int, int> twice) =>
        [.. Arrays(data, [8, 9], [8, 9], big, twice), .. Lists(list, [8, 9], [8, 9], big, twice)];

    private static Scenario[] Arrays(
        int[] data, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("append-count-predicate", Gate.Zero, () =>
            data.Append(8).Count(big)),
        new("append-all-predicate", Gate.Zero, () =>
            data.Append(8).All(big) ? 1 : 0),
        new("append-last-predicate", Gate.Zero, () =>
            data.Append(8).Last(big)),
        new("append-max", Gate.Zero, () =>
            data.Append(8).Max()),
        new("append-aggregate-seed", Gate.Zero, () =>
            data.Append(8).Aggregate(1, (t, x) => t + x)),
        new("prepend-count-predicate", Gate.Zero, () =>
            data.Prepend(8).Count(big)),
        new("prepend-all-predicate", Gate.Zero, () =>
            data.Prepend(8).All(big) ? 1 : 0),
        new("prepend-last-predicate", Gate.Zero, () =>
            data.Prepend(8).Last(big)),
        new("prepend-max", Gate.Zero, () =>
            data.Prepend(8).Max()),
        new("prepend-aggregate-seed", Gate.Zero, () =>
            data.Prepend(8).Aggregate(1, (t, x) => t + x)),
        new("concat-count-predicate", Gate.Zero, () =>
            data.Concat(tail).Count(big)),
        new("concat-all-predicate", Gate.Zero, () =>
            data.Concat(tail).All(big) ? 1 : 0),
        new("concat-last-predicate", Gate.Zero, () =>
            data.Concat(tail).Last(big)),
        new("concat-max", Gate.Zero, () =>
            data.Concat(tail).Max()),
        new("concat-aggregate-seed", Gate.Zero, () =>
            data.Concat(tail).Aggregate(1, (t, x) => t + x)),
        new("where-append-count-predicate", Gate.Zero, () =>
            data.Where(big).Append(8).Count(big)),
        new("where-append-all-predicate", Gate.Zero, () =>
            data.Where(big).Append(8).All(big) ? 1 : 0),
        new("where-append-last-predicate", Gate.Zero, () =>
            data.Where(big).Append(8).Last(big)),
        new("where-append-max", Gate.Zero, () =>
            data.Where(big).Append(8).Max()),
        new("where-append-aggregate-seed", Gate.Zero, () =>
            data.Where(big).Append(8).Aggregate(1, (t, x) => t + x)),
        new("select-concat-count-predicate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Count(big)),
        new("select-concat-all-predicate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).All(big) ? 1 : 0),
        new("select-concat-last-predicate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Last(big)),
        new("select-concat-max", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Max()),
        new("select-concat-aggregate-seed", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Aggregate(1, (t, x) => t + x)),
    ];

    private static Scenario[] Lists(
        List<int> list, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("list-append-count-predicate", Gate.Zero, () =>
            list.Append(8).Count(big)),
        new("list-append-all-predicate", Gate.Zero, () =>
            list.Append(8).All(big) ? 1 : 0),
        new("list-append-last-predicate", Gate.Zero, () =>
            list.Append(8).Last(big)),
        new("list-append-max", Gate.Zero, () =>
            list.Append(8).Max()),
        new("list-append-aggregate-seed", Gate.Zero, () =>
            list.Append(8).Aggregate(1, (t, x) => t + x)),
        new("list-prepend-count-predicate", Gate.Zero, () =>
            list.Prepend(8).Count(big)),
        new("list-prepend-all-predicate", Gate.Zero, () =>
            list.Prepend(8).All(big) ? 1 : 0),
        new("list-prepend-last-predicate", Gate.Zero, () =>
            list.Prepend(8).Last(big)),
        new("list-prepend-max", Gate.Zero, () =>
            list.Prepend(8).Max()),
        new("list-prepend-aggregate-seed", Gate.Zero, () =>
            list.Prepend(8).Aggregate(1, (t, x) => t + x)),
        new("list-concat-count-predicate", Gate.Zero, () =>
            list.Concat(tailList).Count(big)),
        new("list-concat-all-predicate", Gate.Zero, () =>
            list.Concat(tailList).All(big) ? 1 : 0),
        new("list-concat-last-predicate", Gate.Zero, () =>
            list.Concat(tailList).Last(big)),
        new("list-concat-max", Gate.Zero, () =>
            list.Concat(tailList).Max()),
        new("list-concat-aggregate-seed", Gate.Zero, () =>
            list.Concat(tailList).Aggregate(1, (t, x) => t + x)),
        new("list-where-append-count-predicate", Gate.Zero, () =>
            list.Where(big).Append(8).Count(big)),
        new("list-where-append-all-predicate", Gate.Zero, () =>
            list.Where(big).Append(8).All(big) ? 1 : 0),
        new("list-where-append-last-predicate", Gate.Zero, () =>
            list.Where(big).Append(8).Last(big)),
        new("list-where-append-max", Gate.Zero, () =>
            list.Where(big).Append(8).Max()),
        new("list-where-append-aggregate-seed", Gate.Zero, () =>
            list.Where(big).Append(8).Aggregate(1, (t, x) => t + x)),
        new("list-select-concat-count-predicate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Count(big)),
        new("list-select-concat-all-predicate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).All(big) ? 1 : 0),
        new("list-select-concat-last-predicate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Last(big)),
        new("list-select-concat-max", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Max()),
        new("list-select-concat-aggregate-seed", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Aggregate(1, (t, x) => t + x)),
    ];
}
