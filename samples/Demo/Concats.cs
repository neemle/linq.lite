// Concat of a bare array or list with a second one, per root combination, with empty and reference operands.
static class Concats
{
    public static Scenario[] All(
        int[] data, List<int> list, int[] hundred, List<int> hundredList, string[] words) =>
    [
        .. Pairs(data, list, [8, 9], [8, 9]),
        .. Hundred(hundred, hundredList),
        .. Empty(data, [], [8, 9], []),
        new("reference-concat-tolist", Gate.NoMore, () => words.Concat(words).ToList().Count),
        .. Subclass(data, [8, 9], new Marked(data)),
        .. Several(data, list, [8, 9], [8, 9]),
    ];

    private static Scenario[] Several(int[] data, List<int> list, int[] tail, List<int> tailList) =>
    [
        new("concat-concat-count", Gate.Zero, () => data.Concat(tail).Concat(tailList).Count()),
        new("concat-concat-sum", Gate.Zero, () => data.Concat(tail).Concat(tailList).Sum()),
        new("concat-concat-tolist", Gate.NoMore, Items: () => data.Concat(tail).Concat(tail).ToList(), Capacity: false),
        new("list-five-concat-count", Gate.Zero, () =>
            list.Concat(tailList).Concat(tail).Concat(tailList).Concat(tail).Concat(tail).Count()),
        new("list-five-concat-sum", Gate.Zero, () =>
            list.Concat(tailList).Concat(tail).Concat(tailList).Concat(tail).Concat(tail).Sum()),
        new("list-five-concat-tolist", Gate.NoMore, Items: () =>
            list.Concat(tailList).Concat(tail).Concat(tailList).Concat(tail).Concat(tail).ToList(), Capacity: false),
    ];

    private static Scenario[] Pairs(int[] data, List<int> list, int[] tail, List<int> tailList) =>
    [
        new("concat-count", Gate.Zero, () => data.Concat(tail).Count()),
        new("concat-sum", Gate.Zero, () => data.Concat(tail).Sum()),
        new("concat-tolist", Gate.NoMore, Items: () => data.Concat(tail).ToList(), Capacity: false),
        new("concat-list-count", Gate.Zero, () => data.Concat(tailList).Count()),
        new("concat-list-sum", Gate.Zero, () => data.Concat(tailList).Sum()),
        new("concat-list-tolist", Gate.NoMore, Items: () => data.Concat(tailList).ToList(), Capacity: false),
        new("list-concat-count", Gate.Zero, () => list.Concat(tail).Count()),
        new("list-concat-sum", Gate.Zero, () => list.Concat(tail).Sum()),
        new("list-concat-tolist", Gate.NoMore, Items: () => list.Concat(tail).ToList(), Capacity: false),
        new("list-concat-list-count", Gate.Zero, () => list.Concat(tailList).Count()),
        new("list-concat-list-sum", Gate.Zero, () => list.Concat(tailList).Sum()),
        new("list-concat-list-tolist", Gate.NoMore, Items: () => list.Concat(tailList).ToList(), Capacity: false),
    ];

    private static Scenario[] Hundred(int[] hundred, List<int> hundredList) =>
    [
        new("hundred-concat-sum", Gate.Zero, () => hundred.Concat(hundred).Sum()),
        new("hundred-concat-tolist", Gate.NoMore, Items: () => hundred.Concat(hundred).ToList(), Capacity: false),
        new("hundred-list-concat-sum", Gate.Zero, () => hundredList.Concat(hundredList).Sum()),
        new("hundred-list-mix-tolist", Gate.NoMore, Items: () => hundredList.Concat(hundred).ToList(), Capacity: false),
    ];

    private static Scenario[] Empty(int[] data, int[] none, int[] tail, List<int> noneList) =>
    [
        new("empty-concat-count", Gate.Zero, () => none.Concat(tail).Count()),
        new("concat-empty-tolist", Gate.NoMore, Items: () => data.Concat(none).ToList(), Capacity: false),
        new("list-empty-concat-count", Gate.Zero, () => noneList.Concat(noneList).Count()),
        new("list-empty-concat-tolist", Gate.NoMore, Items: () => noneList.Concat(tail).ToList(), Capacity: false),
    ];

    private static Scenario[] Subclass(int[] data, int[] tail, List<int> marked) =>
    [
        new("subclass-list-concat-count", Gate.Info, () => marked.Concat(tail).Count()),
        new("subclass-list-concat-sum", Gate.Info, () => marked.Concat(tail).Sum()),
        new("subclass-list-concat-tolist", Gate.Info, Items: () => marked.Concat(tail).ToList(), Capacity: false),
        new("subclass-operand-concat-count", Gate.Info, () => data.Concat(marked).Count()),
        new("subclass-operand-concat-sum", Gate.Info, () => data.Concat(marked).Sum()),
        new("subclass-operand-concat-tolist", Gate.Info, Items: () => data.Concat(marked).ToList(), Capacity: false),
    ];
}
