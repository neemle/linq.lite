// The terminals that build or compare a collection: over a filtered select, a comparer, and each wrapper over each root.
static class BuiltCollections
{
    private static readonly int[] Second = [8, 9];

    public static Scenario[] All(int[] data, List<int> list) =>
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
    ];
}
