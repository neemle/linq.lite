// The terminals that build or compare a collection: a filtered select, a comparer, each wrapper over each root.
static class BuiltCollections
{
    private static readonly int[] Second = [8, 9];
    private static readonly int[] Above = [200, 201];

    public static Scenario[] All(int[] data, List<int> list, int[] hundred, List<int> hundredList) =>
    [
        new("where-select-to-hash-set", Gate.NoMore, () => data.Where(x => x > 2).Select(x => x * 2).ToHashSet().Count),
        new("list-select-to-hash-set-comparer", Gate.NoMore, () => list
            .Select(x => x + 1).ToHashSet(EqualityComparer<int>.Default).Count),
        new("append-to-hash-set", Gate.NoMore, () => data.Append(8).ToHashSet().Count),
        new("prepend-to-hash-set", Gate.NoMore, () => data.Prepend(8).ToHashSet().Count),
        new("concat-to-hash-set", Gate.NoMore, () => data.Concat(Second).ToHashSet().Count),
        new("list-append-to-hash-set", Gate.NoMore, () => list.Append(8).ToHashSet().Count),
        new("list-prepend-to-hash-set", Gate.NoMore, () => list.Prepend(8).ToHashSet().Count),
        new("list-concat-to-hash-set", Gate.NoMore, () => list.Concat(Second).ToHashSet().Count),
        .. Keyed(hundred, hundredList),
        .. Compared(data, list),
        .. OverAGrid(new[,] { { 1, 2, 3 }, { 4, 5, 6 }, { 7, 8, 9 } }),
        .. OverRanks(new[,,] { { { 1, 2 }, { 3, 4 } }, { { 5, 6 }, { 7, 8 } } }, Bounded()),
        .. Windowed([.. hundred, .. hundred], [.. hundred, .. hundred]),
    ];

    // Cast over a multi-dimensional array: built once from the cells' count, and a position read by its index.
    private static Scenario[] OverAGrid(int[,] grid) =>
    [
        new("grid-cast-select-toarray", Gate.NoMore, Elements: () =>
            grid.Cast<object>().Select(x => (int)x + 1).ToArray()),
        new("grid-cast-select-tolist", Gate.NoMore, Items: () =>
            grid.Cast<object>().Select(x => (int)x + 1).ToList(), Capacity: false),
        new("grid-cast-take-last", Gate.NoMore, () => (int)grid.Cast<object>().Take(5).Last()),
        new("grid-cast-sum", Gate.Zero, () => grid.Cast<int>().Sum()),
        new("grid-cast-where-count", Gate.Zero, () => grid.Cast<int>().Where(x => x > 4).Count()),
        new("grid-cast-elementat", Gate.Zero, () => grid.Cast<int>().ElementAt(4)),
        new("grid-cast-where-tolist", Gate.NoMore, Items: () =>
            grid.Cast<int>().Where(x => x > 4).ToList(), Capacity: false),
    ];

    // The same over three dimensions, and over two that do not start at 0.
    private static Scenario[] OverRanks(int[,,] cube, int[,] bounded) =>
    [
        new("cube-cast-sum", Gate.Zero, () => cube.Cast<int>().Sum()),
        new("cube-cast-where-count", Gate.Zero, () => cube.Cast<int>().Where(x => x > 4).Count()),
        new("bounded-grid-cast-sum", Gate.Zero, () => bounded.Cast<int>().Sum()),
        new("bounded-grid-cast-select-toarray", Gate.NoMore, Elements: () =>
            bounded.Cast<int>().Select(x => x + 1).ToArray()),
    ];

    private static int[,] Bounded()
    {
        var grid = (int[,])Array.CreateInstanceFromArrayType(typeof(int[,]), [2, 3], [1, -1]);
        for (var row = 1; row < 3; row++)
        {
            for (var column = -1; column < 2; column++) grid[row, column] = row * 10 + column;
        }

        return grid;
    }

    // A window of a hundred elements under Append, Prepend and Concat: System.Linq copies it as one span.
    private static Scenario[] Windowed(int[] wide, List<int> wideList) =>
    [
        new("window-append-toarray", Gate.NoMore, Elements: () => wide.Skip(1).Take(100).Append(8).ToArray()),
        new("window-append-tolist", Gate.NoMore, Items: () => wide.Skip(1).Take(100).Append(8).ToList()),
        new("window-prepend-toarray", Gate.NoMore, Elements: () => wide.Skip(1).Take(100).Prepend(8).ToArray()),
        new("window-concat-toarray", Gate.NoMore, Elements: () => wide.Skip(1).Take(100).Concat(Second).ToArray()),
        new("window-concat-tolist", Gate.NoMore, Items: () => wide.Skip(1).Take(100).Concat(Second).ToList()),
        new("list-window-append-toarray", Gate.NoMore, Elements: () => wideList
            .Skip(1).Take(100).Append(8).ToArray()),
        new("list-window-append-tolist", Gate.NoMore, Items: () => wideList.Skip(1).Take(100).Append(8).ToList()),
        new("list-window-prepend-tolist", Gate.NoMore, Items: () => wideList.Skip(1).Take(100).Prepend(8).ToList()),
        new("list-window-concat-toarray", Gate.NoMore, Elements: () => wideList
            .Skip(1).Take(100).Concat(Second).ToArray()),
        new("list-window-concat-tolist", Gate.NoMore, Items: () => wideList.Skip(1).Take(100).Concat(Second).ToList()),
    ];

    private static Scenario[] Compared(int[] data, List<int> list) =>
    [
        new("list-select-sequence-equal", Gate.NoMore, () => list.Select(x => x).SequenceEqual(data) ? 1 : 0),
        new("where-select-sequence-equal", Gate.NoMore, () => data
            .Where(x => x > 2).Select(x => x * 2).SequenceEqual(Second) ? 1 : 0),
        new("append-sequence-equal", Gate.NoMore, () => data.Append(8).SequenceEqual(Second) ? 1 : 0),
        new("prepend-sequence-equal", Gate.NoMore, () => data.Prepend(8).SequenceEqual(Second) ? 1 : 0),
        new("concat-sequence-equal", Gate.NoMore, () => data.Concat(Second).SequenceEqual(data) ? 1 : 0),
        new("list-append-sequence-equal", Gate.NoMore, () => list.Append(8).SequenceEqual(Second) ? 1 : 0),
        new("list-prepend-sequence-equal", Gate.NoMore, () => list.Prepend(8).SequenceEqual(Second) ? 1 : 0),
        new("list-concat-sequence-equal", Gate.NoMore, () => list.Concat(Second).SequenceEqual(list) ? 1 : 0),
    ];

    // Distinct keys: the hundred and what is added around it.
    private static Scenario[] Keyed(int[] hundred, List<int> hundredList) =>
    [
        new("where-select-to-dictionary", Gate.NoMore, () => hundred
            .Where(x => x > 2).Select(x => x * 2).ToDictionary(x => x + 1).Count),
        new("list-select-to-dictionary-elements", Gate.NoMore, () => hundredList
            .Select(x => x + 1).ToDictionary(x => x, x => x * 2).Count),
        new("append-to-dictionary", Gate.NoMore, () => hundred.Append(-1).ToDictionary(x => x).Count),
        new("prepend-to-dictionary", Gate.NoMore, () => hundred.Prepend(-1).ToDictionary(x => x).Count),
        new("concat-to-dictionary", Gate.NoMore, () => hundred.Concat(Above).ToDictionary(x => x).Count),
        new("list-append-to-dictionary", Gate.NoMore, () => hundredList.Append(-1).ToDictionary(x => x).Count),
        new("list-prepend-to-dictionary", Gate.NoMore, () => hundredList.Prepend(-1).ToDictionary(x => x).Count),
        new("list-concat-to-dictionary", Gate.NoMore, () => hundredList.Concat(Above).ToDictionary(x => x).Count),
        new("append-to-dictionary-elements", Gate.NoMore, () => hundred
            .Append(-1).ToDictionary(x => x, x => x).Count),
        new("prepend-to-dictionary-elements", Gate.NoMore, () => hundred
            .Prepend(-1).ToDictionary(x => x, x => x).Count),
        new("concat-to-dictionary-elements", Gate.NoMore, () => hundred
            .Concat(Above).ToDictionary(x => x, x => x).Count),
        new("list-append-to-dictionary-elements", Gate.NoMore, () => hundredList
            .Append(-1).ToDictionary(x => x, x => x).Count),
        new("list-prepend-to-dictionary-elements", Gate.NoMore, () => hundredList
            .Prepend(-1).ToDictionary(x => x, x => x).Count),
        new("list-concat-to-dictionary-elements", Gate.NoMore, () => hundredList
            .Concat(Above).ToDictionary(x => x, x => x).Count),
    ];
}
