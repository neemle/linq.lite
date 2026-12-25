namespace Strict;

// Grouping, joins and the terminals that build a keyed collection.
internal static class Keyed
{
    public static Shape[] All() =>
    [
        new(nameof(ItemGroupByCount), ItemGroupByCount),
        new(nameof(ItemJoinCount), ItemJoinCount),
        new(nameof(ItemLeftJoinCount), ItemLeftJoinCount),
        new(nameof(ItemGroupJoinCount), ItemGroupJoinCount),
        new(nameof(ArrayToHashSet), ArrayToHashSet),
        new(nameof(ArrayToDictionary), ArrayToDictionary),
        new(nameof(ArrayWhereToHashSet), ArrayWhereToHashSet),
    ];

    private static long ItemGroupByCount(Data d) => d.Items.GroupBy(i => i.Key).Count();

    private static long ItemJoinCount(Data d) =>
        d.Items.Join(d.Inner, a => a.Key, b => b.Key, (a, b) => a.Value + b.Value).Count();

    private static long ItemLeftJoinCount(Data d) =>
        d.Items.LeftJoin(d.Inner, a => a.Key, b => b.Key, (a, b) => a.Value).Count();

    private static long ItemGroupJoinCount(Data d) =>
        d.Items.GroupJoin(d.Inner, a => a.Key, b => b.Key, (a, b) => a.Value).Count();

    private static long ArrayToHashSet(Data d) => d.Ints.ToHashSet().Count;

    private static long ArrayToDictionary(Data d) => d.Ints.Distinct().ToDictionary(x => x).Count;

    private static long ArrayWhereToHashSet(Data d) => d.Ints.Where(x => x % 3 != 0).ToHashSet().Count;
}
