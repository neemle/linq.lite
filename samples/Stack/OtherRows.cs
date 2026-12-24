// The rows of LINQ-351 outside the grid, a reference element, five links, windows and open type parameters.
static class OtherRows
{
    private static readonly int[] s_numbers = [1, 2, 3];

    private static readonly List<int> s_list = [1, 2, 3];

    private static readonly string[] s_words = ["a", "b", "c"];

    private static readonly List<string> s_text = ["a", "b", "c"];

    private static readonly Huge[] s_huge = [default, default, default];

    public static readonly Row[] All =
    [
        new("array-select-min",
            () => s_numbers.Select(x => { Meter.Enter(); return x; }).Min()),
        new("array-where-select-sum",
            () => s_numbers.Where(x => { Meter.Enter(); return true; }).Select(x => x).Sum()),
        new("list-five-links-count",
            () => s_list.Where(x => { Meter.Enter(); return true; }).Select(x => x + 1).Where(x => true)
                .Select(x => x + 1).Where(x => true).Count()),
        new("text-list-where-select-toarray",
            () => s_text.Where(x => { Meter.Enter(); return true; }).Select(x => x).ToArray().Length),
        new("text-array-where-select-toarray",
            () => s_words.Where(x => { Meter.Enter(); return true; }).Select(x => x).ToArray().Length),
        new("text-list-where-first",
            () => s_text.Where(x => { Meter.Enter(); return true; }).First().Length),
        new("array-where-count-predicate",
            () => s_numbers.Where(x => { Meter.Enter(); return true; }).Count(x => x > 1)),
        new("array-select-first-predicate",
            () => s_numbers.Select(x => { Meter.Enter(); return x; }).First(x => x > 1)),
        new("array-select-aggregate",
            () => s_numbers.Select(x => { Meter.Enter(); return x; }).Aggregate((sum, x) => sum + x)),
        new("array-skip-select-toarray",
            () => s_numbers.Skip(1).Select(x => { Meter.Enter(); return x; }).ToArray().Length),
        new("array-skip-take-where-count",
            () => s_numbers.Skip(1).Take(2).Where(x => { Meter.Enter(); return true; }).Count()),
        new("open-array-where-first", () => WhereFirst(s_numbers)),
        new("open-huge-array-where-first", () => WhereFirst(s_huge)[0] > 0 ? 1 : 0),
        new("open-array-select-first-or-default", () => SelectFirstOrDefault(s_numbers)),
        new("open-huge-array-select-first-or-default", () => SelectFirstOrDefault(s_huge)[0] > 0 ? 1 : 0),
        new("open-array-where-select-tolist", () => WhereSelectToList(s_numbers)),
    ];

    private static T WhereFirst<T>(T[] items) => items.Where(x => { Meter.Enter(); return true; }).First();

    private static T? SelectFirstOrDefault<T>(T[] items) =>
        items.Select(x => { Meter.Enter(); return x; }).FirstOrDefault();

    private static int WhereSelectToList<T>(T[] items) =>
        items.Where(x => { Meter.Enter(); return true; }).Select(x => x).ToList().Count;
}
