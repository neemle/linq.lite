namespace Strict;

// A terminal on the source itself, with no link before it.
internal static class Terminals
{
    public static Shape[] All() =>
    [
        new(nameof(ArrayCountPredicate), ArrayCountPredicate),
        new(nameof(ListCountPredicate), ListCountPredicate),
        new(nameof(ArraySum), ArraySum),
        new(nameof(ListSum), ListSum),
        new(nameof(ListSumSelector), ListSumSelector),
        new(nameof(ArrayAverage), ArrayAverage, 1),
        new(nameof(ArrayAggregate), ArrayAggregate),
        new(nameof(ListAggregate), ListAggregate),
        new(nameof(ArrayMax), ArrayMax, 1),
        new(nameof(ListMin), ListMin, 1),
        new(nameof(ItemMinBy), ItemMinBy),
        new(nameof(ArrayAnyPredicate), ArrayAnyPredicate),
        new(nameof(ListAll), ListAll),
        new(nameof(ArrayContains), ArrayContains),
        new(nameof(ListFirstPredicate), ListFirstPredicate),
        new(nameof(ArraySingleOrDefaultPredicate), ArraySingleOrDefaultPredicate),
        new(nameof(ArrayLastPredicate), ArrayLastPredicate),
        new(nameof(ListElementAtOrDefault), ListElementAtOrDefault),
        new(nameof(ArrayToList), ArrayToList),
        new(nameof(ListToArray), ListToArray),
        new(nameof(EnumerableToList), EnumerableToList),
        new(nameof(ArraySequenceEqual), ArraySequenceEqual),
    ];

    private static long ArrayCountPredicate(Data d) => d.Ints.Count(x => x % 3 != 0);

    private static long ListCountPredicate(Data d) => d.List.Count(x => x % 3 != 0);

    private static long ArraySum(Data d) => d.Ints.Sum();

    private static long ListSum(Data d) => d.List.Sum();

    private static long ListSumSelector(Data d) => d.List.Sum(x => x * 2);

    private static long ArrayAverage(Data d) => (long)d.Ints.Average();

    private static long ArrayAggregate(Data d) => d.Ints.Aggregate(0, (total, x) => total * 31 + x);

    private static long ListAggregate(Data d) => d.List.Aggregate(0, (total, x) => total * 31 + x);

    private static long ArrayMax(Data d) => d.Ints.Max();

    private static long ListMin(Data d) => d.List.Min();

    private static long ItemMinBy(Data d) => d.Items.MinBy(i => i.Value)?.Value ?? 0;

    private static long ArrayAnyPredicate(Data d) => d.Ints.Any(x => x < 0) ? 1 : 0;

    private static long ListAll(Data d) => d.List.All(x => x >= 0) ? 1 : 0;

    private static long ArrayContains(Data d) => d.Ints.Contains(-1) ? 1 : 0;

    private static long ListFirstPredicate(Data d) => d.List.FirstOrDefault(x => x < 0);

    private static long ArraySingleOrDefaultPredicate(Data d) => d.Ints.SingleOrDefault(x => x == 13);

    private static long ArrayLastPredicate(Data d) => d.Ints.LastOrDefault(x => x % 3 != 0);

    private static long ListElementAtOrDefault(Data d) => d.List.ElementAtOrDefault(5);

    private static long ArrayToList(Data d) => d.Ints.ToList().Count;

    private static long ListToArray(Data d) => d.List.ToArray().Length;

    private static long EnumerableToList(Data d) => d.Lazy.ToList().Count;

    private static long ArraySequenceEqual(Data d) => d.Ints.SequenceEqual(d.Same) ? 1 : 0;
}
