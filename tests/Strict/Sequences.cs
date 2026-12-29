namespace Strict;

// Ordering, reversing, sets and the operators that make one sequence of several or several of one.
internal static class Sequences
{
    public static Shape[] All() =>
    [
        new(nameof(ArrayOrderToArray), ArrayOrderToArray),
        new(nameof(ArrayOrderByFirstOrDefault), ArrayOrderByFirstOrDefault),
        new(nameof(ItemOrderByThenByToList), ItemOrderByThenByToList),
        new(nameof(ArrayReverseToArray), ArrayReverseToArray),
        new(nameof(ListReverseSum), ListReverseSum),
        new(nameof(ArrayDistinctCount), ArrayDistinctCount),
        new(nameof(ListDistinctToList), ListDistinctToList),
        new(nameof(ArrayUnionCount), ArrayUnionCount),
        new(nameof(ArrayExceptToArray), ArrayExceptToArray),
        new(nameof(ArrayIntersectSum), ArrayIntersectSum),
        new(nameof(ItemSelectManySum), ItemSelectManySum),
        new(nameof(ArrayZipCount), ArrayZipCount),
        new(nameof(ArrayChunkCount), ArrayChunkCount),
    ];

    private static long ArrayOrderToArray(Data d) => d.Ints.Order().ToArray().Length;

    private static long ArrayOrderByFirstOrDefault(Data d) => d.Ints.OrderBy(x => -x).FirstOrDefault();

    private static long ItemOrderByThenByToList(Data d) =>
        d.Items.OrderBy(i => i.Key).ThenBy(i => i.Value).ToList().Count;

    private static long ArrayReverseToArray(Data d) => d.Ints.Reverse().ToArray().Length;

    private static long ListReverseSum(Data d) => Enumerable.Reverse(d.List).Sum();

    private static long ArrayDistinctCount(Data d) => d.Ints.Distinct().Count();

    private static long ListDistinctToList(Data d) => d.List.Distinct().ToList().Count;

    private static long ArrayUnionCount(Data d) => d.Ints.Union(d.Same).Count();

    private static long ArrayExceptToArray(Data d) => d.Ints.Except(d.Same).ToArray().Length;

    private static long ArrayIntersectSum(Data d) => d.Ints.Intersect(d.Same).Sum();

    private static long ItemSelectManySum(Data d) => d.Items.SelectMany(i => new[] { i.Key, i.Value }).Sum();

    private static long ArrayZipCount(Data d) => d.Ints.Zip(d.Same).Count();

    private static long ArrayChunkCount(Data d) => d.Ints.Chunk(4).Count();
}
