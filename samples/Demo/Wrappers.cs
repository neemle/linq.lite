// One Append or Prepend over a bare array or list: each answer per root, at two sizes, the empty root and a
// reference item.
static class Wrappers
{
    public static Scenario[] All(
        int[] data, List<int> list, int[] hundred, List<int> hundredList, string[] words) =>
    [
        new("append-count", Gate.Zero, () => data.Append(8).Count()),
        new("append-sum", Gate.Zero, () => data.Append(8).Sum()),
        new("append-tolist", Gate.NoMore, Items: () => data.Append(8).ToList()),
        new("prepend-count", Gate.Zero, () => data.Prepend(8).Count()),
        new("prepend-sum", Gate.Zero, () => data.Prepend(8).Sum()),
        new("prepend-tolist", Gate.NoMore, Items: () => data.Prepend(8).ToList()),
        new("list-append-count", Gate.Zero, () => list.Append(8).Count()),
        new("list-append-sum", Gate.Zero, () => list.Append(8).Sum()),
        new("list-append-tolist", Gate.NoMore, Items: () => list.Append(8).ToList()),
        new("list-prepend-count", Gate.Zero, () => list.Prepend(8).Count()),
        new("list-prepend-sum", Gate.Zero, () => list.Prepend(8).Sum()),
        new("list-prepend-tolist", Gate.NoMore, Items: () => list.Prepend(8).ToList()),
        new("hundred-append-sum", Gate.Zero, () => hundred.Append(8).Sum()),
        new("hundred-append-tolist", Gate.NoMore, Items: () => hundred.Append(8).ToList()),
        new("hundred-prepend-sum", Gate.Zero, () => hundred.Prepend(8).Sum()),
        new("hundred-prepend-tolist", Gate.NoMore, Items: () => hundred.Prepend(8).ToList()),
        new("hundred-list-append-sum", Gate.Zero, () => hundredList.Append(8).Sum()),
        new("hundred-list-append-tolist", Gate.NoMore, Items: () => hundredList.Append(8).ToList()),
        new("hundred-list-prepend-sum", Gate.Zero, () => hundredList.Prepend(8).Sum()),
        new("hundred-list-prepend-tolist", Gate.NoMore, Items: () => hundredList.Prepend(8).ToList()),
        .. Empty([], []),
        new("reference-append-tolist", Gate.NoMore, () => words.Append("z").ToList().Count),
    ];

    private static Scenario[] Empty(int[] none, List<int> noneList) =>
    [
        new("empty-append-count", Gate.Zero, () => none.Append(8).Count()),
        new("empty-prepend-tolist", Gate.NoMore, Items: () => none.Prepend(8).ToList()),
        new("list-empty-prepend-count", Gate.Zero, () => noneList.Prepend(8).Count()),
        new("list-empty-append-tolist", Gate.NoMore, Items: () => noneList.Append(8).ToList()),
    ];
}
