// Where and Select after Append, Prepend and Concat, on a bare array and list.
static class StagesAfterWrappers
{
    public static Scenario[] All(int[] data, List<int> list, Func<int, bool> big, Func<int, int> twice) =>
    [
        .. ArrayItems(data, big, twice),
        .. ArrayOperands(data, [8, 9], [8, 9], big, twice),
        .. ListItems(list, big, twice),
        .. ListOperands(list, [8, 9], [8, 9], big, twice),
    ];

    private static Scenario[] ArrayItems(
        int[] data, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("append-where-count", Gate.Zero, () =>
            data.Append(8).Where(big).Count()),
        new("append-where-sum", Gate.Zero, () =>
            data.Append(8).Where(big).Sum()),
        new("append-where-tolist", Gate.NoMore, Items: () =>
            data.Append(8).Where(big).ToList(), Capacity: false),
        new("append-select-count", Gate.Zero, () =>
            data.Append(8).Select(twice).Count()),
        new("append-select-sum", Gate.Zero, () =>
            data.Append(8).Select(twice).Sum()),
        new("append-select-tolist", Gate.NoMore, Items: () =>
            data.Append(8).Select(twice).ToList(), Capacity: false),
        new("two-append-where-count", Gate.Zero, () =>
            data.Append(8).Prepend(1).Where(big).Count()),
        new("two-append-where-sum", Gate.Zero, () =>
            data.Append(8).Prepend(1).Where(big).Sum()),
        new("two-append-where-tolist", Gate.NoMore, Items: () =>
            data.Append(8).Prepend(1).Where(big).ToList(), Capacity: false),
        new("two-append-select-count", Gate.Zero, () =>
            data.Append(8).Prepend(1).Select(twice).Count()),
        new("two-append-select-sum", Gate.Zero, () =>
            data.Append(8).Prepend(1).Select(twice).Sum()),
        new("two-append-select-tolist", Gate.NoMore, Items: () =>
            data.Append(8).Prepend(1).Select(twice).ToList(), Capacity: false),
    ];

    private static Scenario[] ArrayOperands(
        int[] data, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("concat-where-count", Gate.Zero, () =>
            data.Concat(tail).Where(big).Count()),
        new("concat-where-sum", Gate.Zero, () =>
            data.Concat(tail).Where(big).Sum()),
        new("concat-where-tolist", Gate.NoMore, Items: () =>
            data.Concat(tail).Where(big).ToList(), Capacity: false),
        new("concat-select-count", Gate.Zero, () =>
            data.Concat(tail).Select(twice).Count()),
        new("concat-select-sum", Gate.Zero, () =>
            data.Concat(tail).Select(twice).Sum()),
        new("concat-select-tolist", Gate.NoMore, Items: () =>
            data.Concat(tail).Select(twice).ToList(), Capacity: false),
        new("two-concat-where-count", Gate.Zero, () =>
            data.Concat(tail).Concat(tailList).Where(big).Count()),
        new("two-concat-where-sum", Gate.Zero, () =>
            data.Concat(tail).Concat(tailList).Where(big).Sum()),
        new("two-concat-where-tolist", Gate.NoMore, Items: () =>
            data.Concat(tail).Concat(tailList).Where(big).ToList(), Capacity: false),
        new("two-concat-select-count", Gate.Zero, () =>
            data.Concat(tail).Concat(tailList).Select(twice).Count()),
        new("two-concat-select-sum", Gate.Zero, () =>
            data.Concat(tail).Concat(tailList).Select(twice).Sum()),
        new("two-concat-select-tolist", Gate.NoMore, Items: () =>
            data.Concat(tail).Concat(tailList).Select(twice).ToList(), Capacity: false),
    ];

    private static Scenario[] ListItems(
        List<int> list, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("list-append-where-count", Gate.Zero, () =>
            list.Append(8).Where(big).Count()),
        new("list-append-where-sum", Gate.Zero, () =>
            list.Append(8).Where(big).Sum()),
        new("list-append-where-tolist", Gate.NoMore, Items: () =>
            list.Append(8).Where(big).ToList(), Capacity: false),
        new("list-append-select-count", Gate.Zero, () =>
            list.Append(8).Select(twice).Count()),
        new("list-append-select-sum", Gate.Zero, () =>
            list.Append(8).Select(twice).Sum()),
        new("list-append-select-tolist", Gate.NoMore, Items: () =>
            list.Append(8).Select(twice).ToList(), Capacity: false),
        new("list-two-append-where-count", Gate.Zero, () =>
            list.Append(8).Prepend(1).Where(big).Count()),
        new("list-two-append-where-sum", Gate.Zero, () =>
            list.Append(8).Prepend(1).Where(big).Sum()),
        new("list-two-append-where-tolist", Gate.NoMore, Items: () =>
            list.Append(8).Prepend(1).Where(big).ToList(), Capacity: false),
        new("list-two-append-select-count", Gate.Zero, () =>
            list.Append(8).Prepend(1).Select(twice).Count()),
        new("list-two-append-select-sum", Gate.Zero, () =>
            list.Append(8).Prepend(1).Select(twice).Sum()),
        new("list-two-append-select-tolist", Gate.NoMore, Items: () =>
            list.Append(8).Prepend(1).Select(twice).ToList(), Capacity: false),
    ];

    private static Scenario[] ListOperands(
        List<int> list, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("list-concat-where-count", Gate.Zero, () =>
            list.Concat(tailList).Where(big).Count()),
        new("list-concat-where-sum", Gate.Zero, () =>
            list.Concat(tailList).Where(big).Sum()),
        new("list-concat-where-tolist", Gate.NoMore, Items: () =>
            list.Concat(tailList).Where(big).ToList(), Capacity: false),
        new("list-concat-select-count", Gate.Zero, () =>
            list.Concat(tailList).Select(twice).Count()),
        new("list-concat-select-sum", Gate.Zero, () =>
            list.Concat(tailList).Select(twice).Sum()),
        new("list-concat-select-tolist", Gate.NoMore, Items: () =>
            list.Concat(tailList).Select(twice).ToList(), Capacity: false),
        new("list-two-concat-where-count", Gate.Zero, () =>
            list.Concat(tailList).Concat(tail).Where(big).Count()),
        new("list-two-concat-where-sum", Gate.Zero, () =>
            list.Concat(tailList).Concat(tail).Where(big).Sum()),
        new("list-two-concat-where-tolist", Gate.NoMore, Items: () =>
            list.Concat(tailList).Concat(tail).Where(big).ToList(), Capacity: false),
        new("list-two-concat-select-count", Gate.Zero, () =>
            list.Concat(tailList).Concat(tail).Select(twice).Count()),
        new("list-two-concat-select-sum", Gate.Zero, () =>
            list.Concat(tailList).Concat(tail).Select(twice).Sum()),
        new("list-two-concat-select-tolist", Gate.NoMore, Items: () =>
            list.Concat(tailList).Concat(tail).Select(twice).ToList(), Capacity: false),
    ];
}
