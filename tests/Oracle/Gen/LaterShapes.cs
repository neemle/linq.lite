using LinqLite.Emit;

namespace LinqLite.Oracle;

// The later operators written out, a family of its own; SkipLast and TakeLast do not fold here and are not in it.
internal static class LaterShapes
{
    private const string Second = "new int[] { 5, 9, 3, 9 }";

    private const string Where = ".Where(Trace.Nulled<Func<int, bool>>(row.NullsWhere, "
        + "x => Trace.Pred(\"laterWhere\", x, x % 3 != 0)))";

    private const string Select = ".Select(Trace.Nulled<Func<int, int>>(row.NullsSelect, "
        + "x => Trace.Map(\"laterSelect\", x, x + 1)))";

    private const string Mapped = ".Select(Trace.Nulled<Func<int, int>>(row.NullsSelect, "
        + "x => Trace.Map(\"rest\", x, x * 2)))";

    private const string Made = ".Select(Trace.Nulled<Func<int, string>>(row.NullsSelect, "
        + "x => Trace.MapK(\"laterText\", Trace.Show(x), x, Trace.MakeString(x + 1))))";

    private const string Below = "x => Trace.Pred(\"while\", x, x < 7)";

    private const string Key = "x => Trace.Map(\"key\", x, x % 4)";

    private const string Joined = "(" + Second + ", " + Key + ", y => Trace.Map(\"inner\", y, y % 4), ";

    private const string Pair = "(x, y) => Trace.Map(\"pair\", x, x * 10 + y))";

    private static readonly IReadOnlyList<Shape> Whole = Written();

    public static IReadOnlyList<Shape> All() => Whole;

    private static IReadOnlyList<Shape> Written() =>
    [
        .. from root in CorpusRoots.All
           from shape in Composed().Concat(Yielded()).Concat(Sets()).Concat(Unrepeated()).Concat(Grouped()).Concat(Ordered())
           from terminal in shape.Terminals
           select new Shape(root, shape.Operators, terminal)
           {
               Path = shape.Path,
               Calls = [.. shape.Calls, "." + TerminalForms.Method(terminal) + "()"],
           },
    ];

    private static Spelled One(OperatorKind op, string call, params TerminalKind[] terminals) =>
        new([op], [call], terminals);

    private static Spelled Two(
        OperatorKind first,
        string firstCall,
        OperatorKind second,
        string secondCall,
        params TerminalKind[] terminals) => new([first, second], [firstCall, secondCall], terminals);

    private static IEnumerable<Spelled> Composed() =>
    [
        Two(OperatorKind.Where, Where, OperatorKind.Reverse, ".Reverse()",
            TerminalKind.ToList, TerminalKind.ToArray, TerminalKind.First, TerminalKind.Count),
        Two(OperatorKind.Select, Select, OperatorKind.Reverse, ".Reverse()", TerminalKind.ToArray),
        Two(OperatorKind.Where, Where, OperatorKind.DefaultIfEmpty, ".DefaultIfEmpty()",
            TerminalKind.ToList, TerminalKind.First, TerminalKind.Count),
        Two(OperatorKind.Select, Select, OperatorKind.DefaultIfEmptyValue, ".DefaultIfEmpty(-1)",
            TerminalKind.ToArray, TerminalKind.Max),
    ];

    private static IEnumerable<Spelled> Yielded() =>
    [
        One(OperatorKind.TakeWhile, ".TakeWhile(" + Below + ")",
            TerminalKind.ToList, TerminalKind.Count, TerminalKind.Sum, TerminalKind.First),
        One(OperatorKind.TakeWhileIndexed, ".TakeWhile((x, i) => Trace.PredI(\"while\", x, i, i < 3))",
            TerminalKind.ToArray),
        One(OperatorKind.SkipWhile, ".SkipWhile(" + Below + ")", TerminalKind.ToList, TerminalKind.Count),
        One(OperatorKind.SkipWhileIndexed, ".SkipWhile((x, i) => Trace.PredI(\"while\", x, i, i < 2))",
            TerminalKind.Sum),
        One(OperatorKind.Index, ".Index()", TerminalKind.Count, TerminalKind.Any),
        One(OperatorKind.Chunk, ".Chunk(2)",
            TerminalKind.Count, TerminalKind.Any, TerminalKind.First, TerminalKind.Last),
        One(OperatorKind.SelectMany, ".SelectMany(x => new int[] { x, Trace.Map(\"many\", x, x % 4) })",
            TerminalKind.Sum),
        One(OperatorKind.SelectManyResult,
            ".SelectMany(x => new int[] { x, 1 }, " + Pair, TerminalKind.ToArray),
        One(OperatorKind.Zip, ".Zip(" + Second + ")", TerminalKind.Count),
        One(OperatorKind.ZipSelector, ".Zip(" + Second + ", " + Pair, TerminalKind.ToList, TerminalKind.Sum),
    ];

    private static IEnumerable<Spelled> Sets() =>
    [
        One(OperatorKind.Distinct, ".Distinct()", TerminalKind.ToList, TerminalKind.Count),
        One(OperatorKind.DistinctBy, ".DistinctBy(" + Key + ")", TerminalKind.ToList),
        One(OperatorKind.Union, ".Union(" + Second + ")", TerminalKind.ToArray, TerminalKind.Count),
        One(OperatorKind.UnionBy, ".UnionBy(" + Second + ", " + Key + ")", TerminalKind.ToList),
        One(OperatorKind.Except, ".Except(" + Second + ")", TerminalKind.ToList),
        One(OperatorKind.ExceptBy, ".ExceptBy(" + Second + ", " + Key + ")",
            TerminalKind.ToArray, TerminalKind.Count),
        One(OperatorKind.Intersect, ".Intersect(" + Second + ")", TerminalKind.Count, TerminalKind.ToList),
        One(OperatorKind.IntersectBy, ".IntersectBy(" + Second + ", " + Key + ")", TerminalKind.ToList),
    ];

    // A Distinct behind each of the short chains, with nothing, a list or a lambda and a sum behind it.
    private static IEnumerable<Spelled> Unrepeated() =>
    [
        Two(OperatorKind.Distinct, ".Distinct()", OperatorKind.Select, Mapped, TerminalKind.Sum),
        .. Behind([OperatorKind.Where], Where),
        .. Behind([OperatorKind.Select], Select),
        .. Behind([OperatorKind.Where, OperatorKind.Select], Where, Select),
        Two(OperatorKind.Select, Made, OperatorKind.Distinct, ".Distinct()", TerminalKind.Count, TerminalKind.ToList)
            with { Path = [Domain.Int, Domain.Text, Domain.Text] },
    ];

    private static IEnumerable<Spelled> Behind(OperatorKind[] before, params string[] calls) =>
    [
        new([.. before, OperatorKind.Distinct], [.. calls, ".Distinct()"], [TerminalKind.Count, TerminalKind.ToList]),
        new(
            [.. before, OperatorKind.Distinct, OperatorKind.Select],
            [.. calls, ".Distinct()", Mapped],
            [TerminalKind.Sum]),
    ];

    private static IEnumerable<Spelled> Grouped() =>
    [
        One(OperatorKind.GroupBy, ".GroupBy(" + Key + ")", TerminalKind.Count, TerminalKind.Any),
        One(OperatorKind.GroupByElement, ".GroupBy(" + Key + ", x => x + 1)", TerminalKind.Count),
        One(OperatorKind.GroupByResult, ".GroupBy(" + Key + ", (k, g) => k * 100 + Trace.Total(g))",
            TerminalKind.ToList, TerminalKind.First),
        One(OperatorKind.GroupByElementResult,
            ".GroupBy(" + Key + ", x => x + 1, (k, g) => k * 100 + Trace.Total(g))", TerminalKind.ToArray),
        One(OperatorKind.Join, ".Join" + Joined + Pair,
            TerminalKind.ToList, TerminalKind.Sum, TerminalKind.Count),
        One(OperatorKind.LeftJoin, ".LeftJoin" + Joined + Pair, TerminalKind.ToArray),
        One(OperatorKind.RightJoin, ".RightJoin" + Joined + Pair, TerminalKind.ToList),
        One(OperatorKind.GroupJoin, ".GroupJoin" + Joined + "(x, g) => x * 100 + Trace.Total(g))",
            TerminalKind.ToList, TerminalKind.Count),
    ];

    private static IEnumerable<Spelled> Ordered() =>
    [
        One(OperatorKind.Order, ".Order()", TerminalKind.ToList, TerminalKind.First),
        One(OperatorKind.OrderDescending, ".OrderDescending()", TerminalKind.ToArray),
        One(OperatorKind.OrderBy, ".OrderBy(" + Key + ")",
            TerminalKind.ToList, TerminalKind.First, TerminalKind.Count),
        One(OperatorKind.OrderByDescending, ".OrderByDescending(" + Key + ")",
            TerminalKind.ToArray, TerminalKind.Last),
        Two(OperatorKind.OrderBy, ".OrderBy(" + Key + ")", OperatorKind.ThenBy, ".ThenBy(x => x)",
            TerminalKind.ToList),
        Two(OperatorKind.OrderBy, ".OrderBy(" + Key + ")", OperatorKind.ThenByDescending,
            ".ThenByDescending(x => x)", TerminalKind.First, TerminalKind.ToArray),
    ];

    private sealed record Spelled(OperatorKind[] Operators, string[] Calls, TerminalKind[] Terminals)
    {
        public IReadOnlyList<Domain>? Path { get; init; }
    }
}
