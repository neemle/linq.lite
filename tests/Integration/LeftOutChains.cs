using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

// The chains of family 1 that stay on System.Linq, one program each. The record LEFT OUT OF FAMILY 1 names the same
// entries with their reasons: a chain that gets generated code leaves both.
internal static class LeftOutChains
{
    private const string P = "x => T.P(x)";

    private const string F = "x => T.F(x)";

    private const string Kept = "a.Where(" + P + ")";

    private const string Inner = "new[] { 1, 3 }";

    private const string Keys = "x => x, y => y";

    private const string Declarations = """

        class Outer<T>
        {
            public class Inner
            {
            }
        }
        """;

    // A call named by a method the unit table does not have. An upstream release adds methods: a missing one is left.
    private static readonly (string Method, string Call)[] Methods =
    [
        ("AggregateBy", "AggregateBy(x => x % 2, 0, (t, x) => t + x).Count()"),
        ("AsEnumerable", "AsEnumerable().Count()"),
        ("Average", "Average()"),
        ("Cast", "Cast<int>().Count()"),
        ("Chunk", "Chunk(2).Count()"),
        ("CountBy", "CountBy(x => x % 2).Count()"),
        ("DefaultIfEmpty", "DefaultIfEmpty(7).Sum()"),
        ("Distinct", "Distinct().Count()"),
        ("DistinctBy", "DistinctBy(x => x % 2).Count()"),
        ("Except", "Except(" + Inner + ").Count()"),
        ("ExceptBy", "ExceptBy(" + Inner + ", x => x).Count()"),
        ("FullJoin", "FullJoin(" + Inner + ", " + Keys + ", (x, y) => x).Count()"),
        ("GroupBy", "GroupBy(x => x % 2).Count()"),
        ("GroupJoin", "GroupJoin(" + Inner + ", " + Keys + ", (x, ys) => x).Count()"),
        ("Index", "Index().Count()"),
        ("Intersect", "Intersect(" + Inner + ").Count()"),
        ("IntersectBy", "IntersectBy(" + Inner + ", x => x).Count()"),
        ("Join", "Join(" + Inner + ", " + Keys + ", (x, y) => x).Count()"),
        ("LeftJoin", "LeftJoin(" + Inner + ", " + Keys + ", (x, y) => x).Count()"),
        ("LongCount", "LongCount()"),
        ("MaxBy", "MaxBy(x => x % 3)"),
        ("MinBy", "MinBy(x => x % 3)"),
        ("OfType", "OfType<int>().Count()"),
        ("Order", "Order().First()"),
        ("OrderBy", "OrderBy(x => -x).First()"),
        ("OrderByDescending", "OrderByDescending(x => x).First()"),
        ("OrderDescending", "OrderDescending().First()"),
        ("Reverse", "Reverse().First()"),
        ("RightJoin", "RightJoin(" + Inner + ", " + Keys + ", (x, y) => y).Count()"),
        ("SelectMany", "SelectMany(x => new[] { x, x }).Count()"),
        ("SequenceEqual", "SequenceEqual(" + Inner + ")"),
        ("Shuffle", "Shuffle().Count()"),
        ("SkipLast", "SkipLast(1).Count()"),
        ("SkipWhile", "SkipWhile(x => x < 3).Count()"),
        ("TakeLast", "TakeLast(1).Count()"),
        ("TakeWhile", "TakeWhile(x => x < 3).Count()"),
        ("ToDictionary", "ToDictionary(x => x).Count"),
        ("ToHashSet", "ToHashSet().Count"),
        ("ToLookup", "ToLookup(x => x % 2).Count"),
        ("TryGetNonEnumeratedCount", "TryGetNonEnumeratedCount(out _)"),
        ("Union", "Union(" + Inner + ").Count()"),
        ("UnionBy", "UnionBy(" + Inner + ", x => x % 2).Count()"),
        ("Zip", "Zip(" + Inner + ").Count()"),
    ];

    private static readonly (string Name, string Method, string Call)[] Overloads =
    [
        ("Contains with a comparer", "Contains", "Contains(3, EqualityComparer<int>.Default)"),
        ("ElementAt from the end", "ElementAt", "ElementAt(^1)"),
        ("ElementAtOrDefault from the end", "ElementAtOrDefault", "ElementAtOrDefault(^1)"),
        ("FirstOrDefault with a default", "FirstOrDefault", "FirstOrDefault(-1)"),
        ("FirstOrDefault with a predicate and a default", "FirstOrDefault", "FirstOrDefault(x => x > 9, -1)"),
        ("LastOrDefault with a default", "LastOrDefault", "LastOrDefault(-1)"),
        ("LastOrDefault with a predicate and a default", "LastOrDefault", "LastOrDefault(x => x > 9, -1)"),
        ("SingleOrDefault with a default", "SingleOrDefault", "Where(x => x > 9).SingleOrDefault(-1)"),
        ("SingleOrDefault with a predicate and a default", "SingleOrDefault", "SingleOrDefault(x => x > 9, -1)"),
        ("Max over another number type", "Max", "Select(x => (long)x).Max()"),
        ("Max over a type that is no number", "Max", "Select(x => x.ToString()).Max()"),
        ("Max with a selector", "Max", "Max(" + F + ")"),
        ("Max with a comparer", "Max", "Max(Comparer<int>.Default)"),
        ("Min over another number type", "Min", "Select(x => (long)x).Min()"),
        ("Min over a type that is no number", "Min", "Select(x => x.ToString()).Min()"),
        ("Min with a selector", "Min", "Min(" + F + ")"),
        ("Min with a comparer", "Min", "Min(Comparer<int>.Default)"),
        ("Sum over another number type", "Sum", "Select(x => (long)x).Sum()"),
        ("Sum over a nullable number", "Sum", "Select(x => (int?)x).Sum()"),
        ("Sum with a selector", "Sum", "Sum(" + F + ")"),
    ];

    private static readonly LeftOutChain[] Forms =
    [
        new("a terminal directly on the source", "Console.WriteLine(a.Count());",
            RefusalReason.LinkOutsideUnitTable, "Count"),
        new("a link that reads the elements as a base type",
            "Console.WriteLine(new[] { \"a\" }.Where<object>(x => true).Count());",
            RefusalReason.LinkOutsideUnitTable, "Where"),
        new("an Aggregate that reads the elements as a base type",
            "Console.WriteLine(a.Select(x => \"s\" + x).Aggregate<object>((t, x) => x));",
            RefusalReason.LinkOutsideUnitTable, "Aggregate"),
        new("generic site: an index Select behind a Select",
            "static int Go<T>(T[] s, Func<T, T> f, Func<T, int, T> y) => s.Select(f).Select(y).Count(); "
            + "Console.WriteLine(Go(a, " + F + ", (x, i) => x + i));",
            RefusalReason.LinkOutsideUnitTable, "Select"),
        new("generic site: a Select over an index form behind a Select",
            "static int Go<T>(T[] s, Func<T, T> f, Func<T, int, bool> p) => s.Select(f).Where(p).Select(f).Count(); "
            + "Console.WriteLine(Go(a, " + F + ", (x, i) => i > 0));",
            RefusalReason.LinkOutsideUnitTable, "Select"),
        new("generic site: a seeded Aggregate of the element type over an index form behind a Select",
            "static T Go<T>(T[] s, Func<T, int, bool> p, Func<T, T> f, T seed, Func<T, T, T> g) => "
            + "s.Where(p).Select(f).Aggregate(seed, g); "
            + "Console.WriteLine(Go(a, (x, i) => i > 0, " + F + ", 1, (t, x) => t + x));",
            RefusalReason.TerminalNotEmitted, "Aggregate"),
        new("a chain with no terminal", "foreach (var v in " + Kept + ") Console.WriteLine(v);",
            RefusalReason.NoTerminal, string.Empty),
        new("query syntax", "Console.WriteLine((from x in a where T.P(x) select x).Count());",
            RefusalReason.QuerySyntax, string.Empty),
        new("a source typed as an interface",
            "IEnumerable<int> e = a; Console.WriteLine(e.Where(" + P + ").Count());",
            RefusalReason.RootTypeNotSupported, string.Empty),
        new("an Append to a source of another collection type",
            "Console.WriteLine(new HashSet<int>(a).Append(1).Count());", RefusalReason.LinkOutsideUnitTable, "Append"),
        new("a range of a source of another collection type",
            "Console.WriteLine(new HashSet<int>(a).Take(1..3).Count());", RefusalReason.LinkOutsideUnitTable, "Take"),
        new("a Concat with a source of another collection type behind a link",
            "Console.WriteLine(" + Kept + ".Concat(new HashSet<int>(a)).Count());",
            RefusalReason.LinkOutsideUnitTable, "Concat"),
        new("the static call form", "Console.WriteLine(Enumerable.Where(a, " + P + ").Count());",
            RefusalReason.RootTypeNotSupported, string.Empty),
        new("a chain behind a conditional access",
            "int[]? n = a; Console.WriteLine(n?.Where(" + P + ").Count());",
            RefusalReason.ChainShapeNotSupported, string.Empty),
        new("a chain inside an expression tree",
            "System.Linq.Expressions.Expression<Func<int[], int>> tree = v => v.Where(x => x > 1).Count(); "
            + "Console.WriteLine(tree.Compile()(a));",
            RefusalReason.ChainShapeNotSupported, string.Empty),
        new("a source of tuples",
            "(int, int)[] pairs = { (1, 2) }; Console.WriteLine(pairs.Where(x => x.Item1 > 0).Count());",
            RefusalReason.RootElementNotSupported, string.Empty),
        new("an element type that generated code cannot name, between two Selects",
            "Console.WriteLine(a.Select(x => new { V = x }).Select(y => y.V).Count());",
            RefusalReason.TypeNotNameable, string.Empty),
        new("a type nested in a generic type",
            "Console.WriteLine(" + Kept + ".Aggregate(new Outer<int>.Inner(), (t, x) => t));",
            RefusalReason.TypeTextNotSupported, "Aggregate"),
        new("a chain past the length limit",
            "Console.WriteLine(a" + string.Concat(Enumerable.Repeat(".Where(x => x > 0)", 66)) + ".Count());",
            RefusalReason.ChainTooLong, string.Empty),
        new("a third Skip that a count can drop",
            "Console.WriteLine(" + Kept + ".Skip(1).Where(" + P + ").Skip(1).Where(" + P + ").Skip(1).Count());",
            RefusalReason.CodeSize, "Skip"),
    ];

    private static readonly OperatorKind[] IndexForms = [OperatorKind.WhereIndexed, OperatorKind.SelectIndexed];

    private static readonly OperatorKind[] Ranged = [OperatorKind.TakeRange];

    // A state behind an index form with the links that do not leave it, and a state no index form leaves; [] marks a
    // state over another one.
    private static readonly (string State, OperatorKind[] Links)[] Cells =
    [
        ("OpaqueSequence", Ranged),
        ("IEnumerableSelect", Ranged),
        ("IListSkipTake[]", IndexForms),
        ("IListSkipTakeSelect[]", IndexForms),
        ("IEnumerableWhere[]", IndexForms),
        ("IEnumerableWhereSelect[]", IndexForms),
        ("IEnumerableSkipTake[]", IndexForms),
        ("IteratorSelect[]", IndexForms),
        ("AppendPrepend1[]", IndexForms),
        ("AppendPrependN[]", IndexForms),
        ("Concat2[]", IndexForms),
        ("ConcatN[]", IndexForms),
    ];

    public static IEnumerable<(string State, OperatorKind Link)> ListedCells =>
        Cells.SelectMany(cell => cell.Links.Select(link => (cell.State, link)));

    public static IEnumerable<(string State, OperatorKind Link)> RefusedCells =>
        TableStates.All.SelectMany(RefusedAt).Distinct();

    public static IReadOnlyList<LeftOutChain> All { get; } =
    [
        .. Methods.Where(row => typeof(Enumerable).GetMethods().Any(method => method.Name == row.Method))
            .Select(row => Outside(row.Method, row.Method, row.Call)),
        new("ThenBy", "Console.WriteLine(" + Kept + ".OrderBy(x => x % 2).ThenBy(" + F + ").First());",
            RefusalReason.LinkOutsideUnitTable, "OrderBy"),
        new("ThenByDescending", "Console.WriteLine(" + Kept + ".OrderBy(x => x % 2).ThenByDescending(" + F
            + ").First());", RefusalReason.LinkOutsideUnitTable, "OrderBy"),
        .. Overloads.Select(row => Outside(row.Name, row.Method, row.Call)),
        .. Forms,
        .. CorpusRoots.All.SelectMany(CellChains),
    ];

    public static string Source() => ChainPrograms.Wrap(
        ChainPrograms.Array(5), string.Join('\n', All.Select(chain => chain.Line))) + Declarations;

    private static LeftOutChain Outside(string name, string method, string call) =>
        new(name, "Console.WriteLine(" + Kept + "." + call + ");", RefusalReason.LinkOutsideUnitTable, method);

    private static IEnumerable<(string State, OperatorKind Link)> RefusedAt(UnitState state) =>
        from link in Enum.GetValues<OperatorKind>()
        where state.Next(link) is null
        where OperatorTraits.Indexed(link) || Label(state) is "OpaqueSequence" or "IEnumerableSelect"
        select (Label(state), link);

    private static string Label(UnitState state)
    {
        var kind = state.Kind.ToString();
        return state.Source is not null ? kind + "[]"
            : kind[(kind.StartsWith("Array", StringComparison.Ordinal) ? "Array" : "List").Length..];
    }

    private static IEnumerable<LeftOutChain> CellChains(RootKind root)
    {
        var paths = StatePaths.From(UnitTable.Start(root));
        return ListedCells.SelectMany(cell => paths
            .Where(path => Label(path.Key) == cell.State && path.Key.Next(cell.Link) is null)
            .Take(1)
            .Select(path => new LeftOutChain(
                root + " " + cell.State + " then " + cell.Link,
                "Console.WriteLine(" + (root == RootKind.Array ? "a" : "new List<int>(a)")
                    + string.Concat(path.Value.Append(cell.Link).Select(Text)) + ".Count());",
                RefusalReason.LinkOutsideUnitTable,
                OperatorTraits.Method(cell.Link))));
    }

    private static string Text(OperatorKind link) => link switch
    {
        OperatorKind.Where => ".Where(" + P + ")",
        OperatorKind.Select => ".Select(" + F + ")",
        OperatorKind.WhereIndexed => ".Where((x, i) => T.P(x + i))",
        OperatorKind.SelectIndexed => ".Select((x, i) => T.F(x) + i)",
        OperatorKind.TakeRange => ".Take(1..3)",
        OperatorKind.Concat => ".Concat(" + Inner + ")",
        _ => "." + link + "(1)",
    };
}
