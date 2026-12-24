// Append and Prepend over a bare array or list: each answer per root, at two sizes, the empty root, a reference item
// and several items in both orders.
static class Wrappers
{
    public static Scenario[] All(
        int[] data, List<int> list, int[] hundred, List<int> hundredList, string[] words) =>
    [
        new("append-count", Gate.Zero, () => data.Append(8).Count()),
        new("append-sum", Gate.Zero, () => data.Append(8).Sum()),
        new("append-tolist", Gate.NoMore, Items: () => data.Append(8).ToList(), Capacity: false),
        new("prepend-count", Gate.Zero, () => data.Prepend(8).Count()),
        new("prepend-sum", Gate.Zero, () => data.Prepend(8).Sum()),
        new("prepend-tolist", Gate.NoMore, Items: () => data.Prepend(8).ToList(), Capacity: false),
        new("list-append-count", Gate.Zero, () => list.Append(8).Count()),
        new("list-append-sum", Gate.Zero, () => list.Append(8).Sum()),
        new("list-append-tolist", Gate.NoMore, Items: () => list.Append(8).ToList(), Capacity: false),
        new("list-prepend-count", Gate.Zero, () => list.Prepend(8).Count()),
        new("list-prepend-sum", Gate.Zero, () => list.Prepend(8).Sum()),
        new("list-prepend-tolist", Gate.NoMore, Items: () => list.Prepend(8).ToList(), Capacity: false),
        new("hundred-append-sum", Gate.Zero, () => hundred.Append(8).Sum()),
        new("hundred-append-tolist", Gate.NoMore, Items: () => hundred.Append(8).ToList(), Capacity: false),
        new("hundred-prepend-sum", Gate.Zero, () => hundred.Prepend(8).Sum()),
        new("hundred-prepend-tolist", Gate.NoMore, Items: () => hundred.Prepend(8).ToList(), Capacity: false),
        new("hundred-list-append-sum", Gate.Zero, () => hundredList.Append(8).Sum()),
        new("hundred-list-append-tolist", Gate.NoMore, Items: () => hundredList.Append(8).ToList(), Capacity: false),
        new("hundred-list-prepend-sum", Gate.Zero, () => hundredList.Prepend(8).Sum()),
        new("hundred-list-prepend-tolist", Gate.NoMore, Items: () => hundredList.Prepend(8).ToList(), Capacity: false),
        .. Empty([], []),
        new("reference-append-tolist", Gate.NoMore, () => words.Append("z").ToList().Count),
        .. Subclass(new Marked(data)),
        .. Several(data, list),
    ];

    private static Scenario[] Several(int[] data, List<int> list) =>
    [
        new("append-prepend-count", Gate.Zero, () => data.Append(8).Prepend(7).Count()),
        new("append-prepend-sum", Gate.Zero, () => data.Append(8).Prepend(7).Sum()),
        new("prepend-append-tolist", Gate.NoMore, Items: () => data.Prepend(8).Append(7).ToList(), Capacity: false),
        new("append-append-tolist", Gate.NoMore, Items: () => list.Append(8).Append(7).ToList(), Capacity: false),
        new("list-prepend-prepend-count", Gate.Zero, () => list.Prepend(8).Prepend(7).Count()),
        new("list-prepend-prepend-sum", Gate.Zero, () => list.Prepend(8).Prepend(7).Sum()),
        new("five-items-count", Gate.Zero, () => data.Append(1).Prepend(2).Append(3).Prepend(4).Prepend(5).Count()),
        new("five-items-sum", Gate.Zero, () => data.Append(1).Prepend(2).Append(3).Prepend(4).Prepend(5).Sum()),
        new(
            "list-five-items-tolist",
            Gate.NoMore,
            Items: () => list.Append(1).Prepend(2).Append(3).Prepend(4).Prepend(5).ToList(),
            Capacity: false),
    ];

    // System.Linq answers a list subclass from the link on. These rows read what the interception around its two calls
    // costs; they are informational, because a site that is intercepted cannot run fewer instructions than it.
    private static Scenario[] Subclass(List<int> marked) =>
    [
        new("subclass-list-append-count", Gate.NoMore, () => marked.Append(8).Count()),
        new("subclass-list-append-sum", Gate.Info, () => marked.Append(8).Sum()),
        new("subclass-list-append-tolist", Gate.Info, Items: () => marked.Append(8).ToList(), Capacity: false),
        new("subclass-list-prepend-count", Gate.NoMore, () => marked.Prepend(8).Count()),
        new("subclass-list-prepend-sum", Gate.Info, () => marked.Prepend(8).Sum()),
        new("subclass-list-prepend-tolist", Gate.Info, Items: () => marked.Prepend(8).ToList(), Capacity: false),
    ];

    private static Scenario[] Empty(int[] none, List<int> noneList) =>
    [
        new("empty-append-count", Gate.Zero, () => none.Append(8).Count()),
        new("empty-prepend-tolist", Gate.NoMore, Items: () => none.Prepend(8).ToList(), Capacity: false),
        new("list-empty-prepend-count", Gate.Zero, () => noneList.Prepend(8).Count()),
        new("list-empty-append-tolist", Gate.NoMore, Items: () => noneList.Append(8).ToList(), Capacity: false),
    ];
}
