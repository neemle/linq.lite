using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

internal sealed record CarriedRow(RootKind Root, string Chain)
{
    private static readonly Dictionary<OperatorKind, string> Links = new()
    {
        { OperatorKind.Where, "Where(x => H.Hit(x.V != 2))" },
        { OperatorKind.WhereIndexed, "Where((x, i) => H.Hit(x.V != 2 && i < 4))" },
        { OperatorKind.Skip, "Skip(1)" },
        { OperatorKind.Take, "Take(3)" },
        { OperatorKind.Append, "Append(H.Made(one))" },
        { OperatorKind.Prepend, "Prepend(H.Made(one))" },
        { OperatorKind.Concat, "Concat(H.Made(all))" },
        { OperatorKind.Select, "Select(x => H.Made(new { V = x.V + 1 }))" },
        { OperatorKind.SelectIndexed, "Select((x, i) => H.Made(new { V = x.V + i }))" },
    };

    private static readonly Dictionary<TerminalKind, string> Terminals = new()
    {
        { TerminalKind.Count, "Count()" },
        { TerminalKind.CountPredicate, "Count(x => H.Hit(x.V > 2))" },
        { TerminalKind.Any, "Any()" },
        { TerminalKind.AnyPredicate, "Any(x => H.Hit(x.V > 2))" },
        { TerminalKind.AllPredicate, "All(x => H.Hit(x.V < 4))" },
        { TerminalKind.ToList, "ToList()" },
        { TerminalKind.ToArray, "ToArray()" },
        { TerminalKind.First, "First()" },
        { TerminalKind.FirstOrDefault, "FirstOrDefault()" },
        { TerminalKind.FirstPredicate, "First(x => H.Hit(x.V > 2))" },
        { TerminalKind.FirstOrDefaultPredicate, "FirstOrDefault(x => H.Hit(x.V > 9))" },
        { TerminalKind.Last, "Last()" },
        { TerminalKind.LastOrDefault, "LastOrDefault()" },
        { TerminalKind.LastPredicate, "Last(x => H.Hit(x.V < 5))" },
        { TerminalKind.LastOrDefaultPredicate, "LastOrDefault(x => H.Hit(x.V > 9))" },
        { TerminalKind.Single, "Single()" },
        { TerminalKind.SingleOrDefault, "SingleOrDefault()" },
        { TerminalKind.SinglePredicate, "Single(x => H.Hit(x.V == 3))" },
        { TerminalKind.SingleOrDefaultPredicate, "SingleOrDefault(x => H.Hit(x.V > 3))" },
        { TerminalKind.ElementAt, "ElementAt(1)" },
        { TerminalKind.ElementAtOrDefault, "ElementAtOrDefault(9)" },
        { TerminalKind.Contains, "Contains(VALUE)" },
        { TerminalKind.Aggregate, "Aggregate((t, x) => H.Hit(x.V > 2) ? x : t)" },
        { TerminalKind.AggregateSeed, "Aggregate(1, (t, x) => t * 3 + x.V)" },
        { TerminalKind.AggregateSelector, "Aggregate(1, (t, x) => t * 3 + x.V, t => \"r\" + t)" },
    };

    private static readonly string[] Numbers =
    [
        "Count()", "Count(v => H.Hit(v > 2))", "Any()", "Any(v => H.Hit(v > 2))", "All(v => H.Hit(v < 4))",
        "Sum()", "Min()", "Max()", "ToList()", "ToArray()", "First()", "First(v => H.Hit(v > 9))",
        "FirstOrDefault()", "Last()", "LastOrDefault(v => H.Hit(v > 2))", "Single()",
        "SingleOrDefault(v => H.Hit(v == 3))", "ElementAt(1)", "ElementAtOrDefault(9)", "Contains(3)",
        "Aggregate((t, v) => t * 3 + v)", "Aggregate(1, (t, v) => t * 3 + v)",
        "Aggregate(1, (t, v) => t * 3 + v, t => \"r\" + t)",
    ];

    private static readonly TerminalKind[] Covering =
        [TerminalKind.Count, TerminalKind.ToList, TerminalKind.LastOrDefault];

    private static readonly TerminalKind[] Every = [.. Terminals.Keys];

    public string Statement => "H.Run(\"" + Root + " " + Chain.Replace("\"", "'", StringComparison.Ordinal)
        + "\", () => " + (Root == RootKind.Array ? "a" : "l") + "." + Chain + ");";

    // Every terminal behind each single link, and three terminals behind each adjacent pair the table accepts.
    public static IEnumerable<CarriedRow> Over(params OperatorKind[] links) =>
        from root in new[] { RootKind.Array, RootKind.List }
        from path in Paths(links)
        where !path.Zip(path.Skip(1), AddsAnIndexedSelect).Any(added => added)
        from terminal in path.Length == 1 ? Every : Covering
        where UnitTable.Fold(root, path, terminal).Accepted
        select new CarriedRow(root, Text(path, terminal));

    public static IEnumerable<CarriedRow> Windowed =>
        from root in new[] { RootKind.Array, RootKind.List }
        from link in new[]
        {
            "Skip(1).", "Take(3).", "Skip(1).Take(2).", "Where((v, i) => H.Hit(i != 1)).", "Select((v, i) => v + i).",
        }
        from call in new[]
        {
            "Aggregate(H.Made(new { S = 0 }), (t, v) => H.Made(new { S = t.S + v }))",
            "Aggregate(H.Made(new { S = 0 }), (t, v) => new { S = t.S + v }, t => H.Made(new { R = t.S }))",
            "Aggregate(0, (t, v) => t + v, t => new { R = H.Made(t) })",
        }
        select new CarriedRow(root, "Select(x => (int)x.V)." + link + call);

    public static IEnumerable<CarriedRow> Stored =>
        from root in new[] { RootKind.Array, RootKind.List }
        from path in new[] { string.Empty, "Where(x => H.Hit(x.V != 2)).", "Skip(1)." }
        from call in new[]
        {
            "ToHashSet()", "ToDictionary(x => x.V)", "ToDictionary(x => x.V, x => x)", "SequenceEqual(H.Seen(all))",
            "SequenceEqual(H.Listed(all))",
        }
        select new CarriedRow(root, path + call);

    public static IEnumerable<CarriedRow> Behind(string path) =>
        from root in new[] { RootKind.Array, RootKind.List }
        from call in Numbers
        select new CarriedRow(root, path + call);

    private static bool AddsAnIndexedSelect(OperatorKind before, OperatorKind link) =>
        OperatorTraits.Maps(link) && OperatorTraits.Maps(before)
        && (OperatorTraits.Indexed(link) || OperatorTraits.Indexed(before));

    private static IEnumerable<OperatorKind[]> Paths(OperatorKind[] links) =>
        links.Select(link => new[] { link }).Concat(links.SelectMany(_ => links, (one, two) => new[] { one, two }));

    private static string Text(OperatorKind[] path, TerminalKind terminal)
    {
        var value = path.Any(OperatorTraits.Maps) ? "new { V = 3 }" : "one";
        return string.Join(".", path.Select(link => Links[link])) + "."
            + Terminals[terminal].Replace("VALUE", value, StringComparison.Ordinal);
    }
}
