// ToArray and ToList over a wrapper with 0, 4, 8, 16 and 100 kept elements (LINQ-559).
static class KeptSizes
{
    public static Scenario[] All(int[] hundred) =>
    [
        .. None([], [8, 9], [6, 5]),
        .. Four([0, 1, 2, 3], [8, 9], [6, 5]),
        .. Eight([0, 1, 2, 3, 4, 5, 6, 7], [8, 9], [6, 5]),
        .. Sixteen([0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15], [8, 9], [6, 5]),
        .. Hundred(hundred, [8, 9], [6, 5]),
    ];

    private static Scenario[] None(int[] none, int[] tail, int[] end) =>
    [
        new("kept-0-where-append-append-toarray", Gate.NoMore, Elements: () =>
            none.Where(x => x >= 0).Append(8).Append(7).ToArray()),
        new("kept-0-where-append-tolist", Gate.NoMore, Items: () =>
            none.Where(x => x >= 0).Append(8).ToList(), Capacity: false),
        new("kept-0-where-concat-tolist", Gate.NoMore, Items: () =>
            none.Where(x => x >= 0).Concat(tail).ToList(), Capacity: false),
        new("kept-0-select-concat-concat-tolist", Gate.NoMore, Items: () =>
            none.Select(x => x + 1).Concat(tail).Concat(end).ToList(), Capacity: false),
    ];

    private static Scenario[] Four(int[] four, int[] tail, int[] end) =>
    [
        new("kept-4-where-append-append-toarray", Gate.NoMore, Elements: () =>
            four.Where(x => x >= 0).Append(8).Append(7).ToArray()),
        new("kept-4-where-append-tolist", Gate.NoMore, Items: () =>
            four.Where(x => x >= 0).Append(8).ToList(), Capacity: false),
        new("kept-4-where-concat-tolist", Gate.NoMore, Items: () =>
            four.Where(x => x >= 0).Concat(tail).ToList(), Capacity: false),
        new("kept-4-select-concat-concat-tolist", Gate.NoMore, Items: () =>
            four.Select(x => x + 1).Concat(tail).Concat(end).ToList(), Capacity: false),
    ];

    private static Scenario[] Eight(int[] eight, int[] tail, int[] end) =>
    [
        new("kept-8-where-append-append-toarray", Gate.NoMore, Elements: () =>
            eight.Where(x => x >= 0).Append(8).Append(7).ToArray()),
        new("kept-8-where-append-tolist", Gate.NoMore, Items: () =>
            eight.Where(x => x >= 0).Append(8).ToList(), Capacity: false),
        new("kept-8-where-concat-tolist", Gate.NoMore, Items: () =>
            eight.Where(x => x >= 0).Concat(tail).ToList(), Capacity: false),
        new("kept-8-select-concat-concat-tolist", Gate.NoMore, Items: () =>
            eight.Select(x => x + 1).Concat(tail).Concat(end).ToList(), Capacity: false),
    ];

    private static Scenario[] Sixteen(int[] sixteen, int[] tail, int[] end) =>
    [
        new("kept-16-where-append-append-toarray", Gate.NoMore, Elements: () =>
            sixteen.Where(x => x >= 0).Append(8).Append(7).ToArray()),
        new("kept-16-where-append-tolist", Gate.NoMore, Items: () =>
            sixteen.Where(x => x >= 0).Append(8).ToList(), Capacity: false),
        new("kept-16-where-concat-tolist", Gate.NoMore, Items: () =>
            sixteen.Where(x => x >= 0).Concat(tail).ToList(), Capacity: false),
        new("kept-16-select-concat-concat-tolist", Gate.NoMore, Items: () =>
            sixteen.Select(x => x + 1).Concat(tail).Concat(end).ToList(), Capacity: false),
    ];

    private static Scenario[] Hundred(int[] hundred, int[] tail, int[] end) =>
    [
        new("kept-100-where-append-append-toarray", Gate.NoMore, Elements: () =>
            hundred.Where(x => x >= 0).Append(8).Append(7).ToArray()),
        new("kept-100-where-append-tolist", Gate.NoMore, Items: () =>
            hundred.Where(x => x >= 0).Append(8).ToList(), Capacity: false),
        new("kept-100-where-concat-tolist", Gate.NoMore, Items: () =>
            hundred.Where(x => x >= 0).Concat(tail).ToList(), Capacity: false),
        new("kept-100-select-concat-concat-tolist", Gate.NoMore, Items: () =>
            hundred.Select(x => x + 1).Concat(tail).Concat(end).ToList(), Capacity: false),
    ];
}
