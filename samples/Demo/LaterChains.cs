// The operators past Where, Select, Skip, Take and the wrappers, in the shapes programs write them.
static class LaterChains
{
    public static Scenario[] All(
        int[] data, List<int> list, int[] hundred, List<int> hundredList, string[] words) =>
    [
        .. Ends(data, list, hundred, hundredList),
        .. Sets(data, list, hundred, hundredList, words),
        .. Flattened(data, list, hundred),
        .. Sorted(hundred, LaterData.Orders(30)),
        .. Grouped(words, LaterData.Orders(30), LaterData.Orders(0)),
        .. Joined(LaterData.Users(6), LaterData.Orders(30), LaterData.Orders(0)),
    ];

    private static Scenario[] Ends(int[] data, List<int> list, int[] hundred, List<int> hundredList) =>
    [
        new("reverse-where-tolist", Gate.NoMore, Items: () =>
            data.Where(x => x > 2).Reverse().ToList(), Capacity: false),
        new("reverse-list-select-toarray", Gate.NoMore, Elements: () =>
            list.Select(x => x + 1).Reverse().ToArray()),
        new("reverse-where-first", Gate.NoMore, () => hundred.Where(x => x < 60).Reverse().FirstOrDefault()),
        new("chunk-count", Gate.NoMore, () => hundred.Chunk(8).Count()),
        new("chunk-sizes-sum", Gate.NoMore, () => hundredList.Chunk(7).Select(c => c.Length).Sum()),
        new("chunk-last", Gate.NoMore, Elements: () => data.Chunk(4).Last()),
        new("take-while-sum", Gate.NoMore, () => hundred.TakeWhile(x => x < 40).Sum()),
        new("take-while-list-tolist", Gate.NoMore, Items: () =>
            list.TakeWhile(x => x < 9).ToList(), Capacity: false),
        new("take-while-indexed-count", Gate.NoMore, () => hundred.TakeWhile((x, i) => i < 30).Count()),
        new("skip-while-tolist", Gate.NoMore, Items: () => data.SkipWhile(x => x < 5).ToList(), Capacity: false),
        new("skip-while-indexed-sum", Gate.NoMore, () => hundredList.SkipWhile((x, i) => i < 90).Sum()),
        new("skip-last-sum", Gate.NoMore, () => data.SkipLast(3).Sum()),
        new("skip-last-where-count", Gate.NoMore, () => hundred.Where(x => x > 2).SkipLast(3).Count()),
        new("take-last-toarray", Gate.NoMore, Elements: () => hundred.TakeLast(10).ToArray()),
        new("take-last-list-tolist", Gate.NoMore, Items: () => hundredList.TakeLast(5).ToList(), Capacity: false),
        new("default-first", Gate.NoMore, () => data.Where(x => x > 100).DefaultIfEmpty().First()),
        new("default-value-max", Gate.NoMore, () => list.Where(x => x > 100).DefaultIfEmpty(-1).Max()),
        new("default-list-tolist", Gate.NoMore, Items: () =>
            list.Select(x => x * 2).DefaultIfEmpty().ToList(), Capacity: false),
        new("index-count", Gate.NoMore, () => data.Index().Count()),
    ];

    private static Scenario[] Sets(
        int[] data, List<int> list, int[] hundred, List<int> hundredList, string[] words)
    {
        int[] other = [1, 3, 5, 7, 9, 11, 1000];
        byte[] bytes = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3];
        string[] more = ["BB", "CCC", "f"];
        return
        [
            new("distinct-count", Gate.NoMore, () => data.Distinct().Count()),
            new("distinct-bytes-count", Gate.NoMore, () => bytes.Distinct().Count()),
            new("distinct-list-tolist", Gate.NoMore, Items: () => list.Distinct().ToList(), Capacity: false),
            new("distinct-words-count", Gate.NoMore, () =>
                words.Distinct(StringComparer.OrdinalIgnoreCase).Count()),
            new("distinct-by-count", Gate.NoMore, () => words.DistinctBy(w => w.Length).Count()),
            new("union-toarray", Gate.NoMore, Elements: () => data.Union(other).ToArray()),
            new("union-comparer-toarray", Gate.NoMore, Elements: () =>
                words.Union(more, StringComparer.OrdinalIgnoreCase).ToArray()),
            new("union-by-count", Gate.NoMore, () => hundred.UnionBy(other, x => x % 10).Count()),
            new("union-by-list-tolist", Gate.NoMore, Items: () =>
                list.UnionBy(other, x => x % 4).ToList(), Capacity: false),
            new("except-tolist", Gate.NoMore, Items: () => data.Except(other).ToList(), Capacity: false),
            new("except-comparer-toarray", Gate.NoMore, Elements: () =>
                words.Except(more, StringComparer.OrdinalIgnoreCase).ToArray()),
            new("except-by-count", Gate.NoMore, () => hundredList.ExceptBy(other, x => x % 20).Count()),
            new("except-by-toarray", Gate.NoMore, Elements: () => data.ExceptBy(other, x => x).ToArray()),
            new("intersect-count", Gate.NoMore, () => list.Intersect(other).Count()),
            new("intersect-comparer-count", Gate.NoMore, () =>
                words.Intersect(more, StringComparer.OrdinalIgnoreCase).Count()),
            new("intersect-by-tolist", Gate.NoMore, Items: () =>
                hundred.IntersectBy(other, x => x % 8).ToList(), Capacity: false),
        ];
    }

    private static Scenario[] Flattened(int[] data, List<int> list, int[] hundred)
    {
        int[] other = [2, 4, 6, 8];
        int[] third = [1, 2, 3];
        return
        [
            new("many-sum", Gate.NoMore, () => data.SelectMany(x => new[] { x, x + 1 }).Sum()),
            new("many-indexed-sum", Gate.NoMore, () => list.SelectMany((x, i) => new[] { i }).Sum()),
            new("many-result-tolist", Gate.NoMore, Items: () => data
                .SelectMany(x => other, (x, y) => x + y)
                .ToList(), Capacity: false),
            new("many-indexed-result-sum", Gate.NoMore, () =>
                list.SelectMany((x, i) => third, (x, y) => x * y).Sum()),
            new("zip-count", Gate.NoMore, () => data.Zip(hundred).Count()),
            new("zip-result-tolist", Gate.NoMore, Items: () =>
                list.Zip(hundred, (a, b) => a + b).ToList(), Capacity: false),
            new("zip-three-count", Gate.NoMore, () => data.Zip(other, third).Count()),
        ];
    }

    private static Scenario[] Sorted(int[] hundred, List<LaterOrder> orders) =>
    [
        new("order-toarray", Gate.NoMore, Elements: () => hundred.Order().ToArray()),
        new("order-descending-first", Gate.NoMore, () => hundred.OrderDescending().First()),
        new("order-by-tolist", Gate.NoMore, Items: () =>
            orders.OrderBy(o => o.Total).Select(o => o.Id).ToList(), Capacity: false),
        new("order-by-descending-first", Gate.NoMore, () => orders.OrderByDescending(o => o.Total).First().Id),
        new("order-then-by-toarray", Gate.NoMore, Elements: () => orders
            .OrderBy(o => o.User)
            .ThenBy(o => o.Total)
            .Select(o => o.Id)
            .ToArray()),
        new("order-then-by-descending-first", Gate.NoMore, () => orders
            .OrderBy(o => o.User)
            .ThenByDescending(o => o.Total)
            .First().Id),
        new("order-page-tolist", Gate.NoMore, Items: () => orders
            .OrderBy(o => o.Total)
            .Skip(10)
            .Take(5)
            .Select(o => o.Id)
            .ToList(), Capacity: false),
    ];

    private static Scenario[] Grouped(string[] words, List<LaterOrder> orders, List<LaterOrder> none) =>
    [
        new("group-count", Gate.NoMore, () => orders.GroupBy(o => o.User).Count()),
        new("group-empty-count", Gate.NoMore, () => none.GroupBy(o => o.User).Count()),
        new("group-keys-toarray", Gate.NoMore, Elements: () => words
            .GroupBy(w => w.Length)
            .Select(g => g.Key)
            .ToArray()),
        new("group-element-count", Gate.NoMore, () => orders.GroupBy(o => o.User, o => o.Total).Count()),
        new("group-result-tolist", Gate.NoMore, Items: () => orders
            .GroupBy(o => o.User, (k, g) => k * 1000 + Totals(g))
            .ToList(), Capacity: false),
        new("group-element-result-tolist", Gate.NoMore, Items: () => orders
            .GroupBy(o => o.User, o => o.Total, (k, g) => k * 1000 + Added(g))
            .ToList(), Capacity: false),
    ];

    private static Scenario[] Joined(List<LaterUser> users, List<LaterOrder> orders, List<LaterOrder> none) =>
    [
        new("join-sum", Gate.NoMore, () => users.Join(orders, u => u.Id, o => o.User, (u, o) => o.Total).Sum()),
        new("join-tolist", Gate.NoMore, Items: () => users
            .Join(orders, u => u.Id, o => o.User, (u, o) => u.Id * 1000 + o.Id)
            .ToList(), Capacity: false),
        new("join-take-tolist", Gate.NoMore, Items: () => users
            .Join(orders, u => u.Id, o => o.User, (u, o) => u.Id * 1000 + o.Id)
            .Take(5)
            .ToList(), Capacity: false),
        new("join-empty-count", Gate.NoMore, () =>
            users.Join(none, u => u.Id, o => o.User, (u, o) => u.Id).Count()),
        new("left-join-toarray", Gate.NoMore, Elements: () => users
            .LeftJoin(orders, u => u.Id, o => o.User, (u, o) => o == null ? -u.Id : o.Total)
            .ToArray()),
        new("right-join-tolist", Gate.NoMore, Items: () => users
            .RightJoin(orders, u => u.Id, o => o.User, (u, o) => u == null ? -o.Id : o.Total)
            .ToList(), Capacity: false),
        new("group-join-tolist", Gate.NoMore, Items: () => users
            .GroupJoin(orders, u => u.Id, o => o.User, (u, os) => u.Id * 1000 + Totals(os))
            .ToList(), Capacity: false),
        new("group-join-sum", Gate.NoMore, () => users
            .GroupJoin(orders, u => u.Id, o => o.User, (u, os) => u.Id)
            .Sum()),
    ];

    // Called without a type name, so that the report reads no call of a scenario in them.
    private static int Added(IEnumerable<int> values)
    {
        var sum = 0;
        foreach (var value in values) sum += value;
        return sum;
    }

    private static int Totals(IEnumerable<LaterOrder> orders)
    {
        var sum = 0;
        foreach (var order in orders) sum += order.Total;
        return sum;
    }
}
