namespace LinqLite.Integration.Tests;

internal static class ReleaseShapes
{
    public const int LongestChain = 5;

    public static readonly string[] Terminals =
        [
            "Count", "Sum", "ToList", "CountPredicate", "AnyPredicate", "AllPredicate", "Any", "First",
            "FirstOrDefault", "Last", "LastOrDefault", "FirstPredicate", "FirstOrDefaultPredicate", "LastPredicate",
            "LastOrDefaultPredicate", "Single", "SingleOrDefault", "SinglePredicate", "SingleOrDefaultPredicate",
            "ElementAt", "ElementAtOrDefault", "Contains", "ToArray", "Min", "Max", "Aggregate", "AggregateSeed",
            "AggregateSelector",
        ];

    public static bool OverInt(string terminal) => terminal is "Sum" or "Min" or "Max";

    public static IEnumerable<string> Sequences() =>
        from length in Enumerable.Range(1, LongestChain)
        from bits in Enumerable.Range(0, 1 << length)
        select string.Concat(Enumerable.Range(0, length).Select(link => (bits >> link & 1) == 0 ? 'W' : 'S'));

    public static IEnumerable<ReleaseShape> All() =>
        from generic in new[] { false, true }
        from overList in new[] { false, true }
        from terminal in Terminals
        from operators in Sequences()
        where !generic || !OverInt(terminal) || operators.Contains('S')
        select new ReleaseShape(operators, terminal, overList, generic);

    public static IEnumerable<string> Batches() => All().Select(shape => shape.Batch).Distinct();

    public static ReleaseShape[] Batch(string name) => [.. All().Where(shape => shape.Batch == name)];
}
