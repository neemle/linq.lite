using LinqLite.Emit;

namespace LinqLite.Oracle;

// Chains at a generic call site (LINQ-340, 354, 355): each runs for a value type, for string and for a class.
internal static class GenericShapes
{
    public static readonly IReadOnlyList<string> Instantiations =
    [
        "<int>(row, v => v, Trace.Key)", "<string>(row, Trace.MakeString, Trace.Key)",
        "<Box>(row, Trace.MakeBox, Trace.Key)",
    ];

    private static readonly SpelledKind Open = new("OpenFold")
    {
        Item = "make",
        Key = "key(@)",
        Selected = "make(@)",
        SelectedKey = "key(@)",
        Accumulator = "make(@)",
        AccumulatorKey = "key(@)",
        Result = "make(@)",
        Held = "Trace.Held(source)",
        TypeParameter = "<T>",
        Parameters = ", Func<int, T> make, Func<T, int> key",
        Instantiations = Instantiations,
    };

    private static readonly SpelledKind Closed = Open with
    {
        Name = "ClosedFold",
        Accumulator = "@",
        AccumulatorKey = "@",
        Result = "\"r\" + @",
        Narrows = true,
    };

    private static readonly OperatorKind[][] Indexed =
    [
        [OperatorKind.WhereIndexed],
        [OperatorKind.SelectIndexed],
        [OperatorKind.WhereIndexed, OperatorKind.WhereIndexed],
        [OperatorKind.WhereIndexed, OperatorKind.Select],
        [OperatorKind.SelectIndexed, OperatorKind.Where],
        [OperatorKind.Where, OperatorKind.SelectIndexed],
        [OperatorKind.Select, OperatorKind.WhereIndexed],
        [OperatorKind.WhereIndexed, OperatorKind.SelectIndexed],
        [OperatorKind.SelectIndexed, OperatorKind.WhereIndexed],
    ];

    private static readonly OperatorKind[][] Folded =
    [
        [OperatorKind.Select],
        [OperatorKind.Where, OperatorKind.Select],
        [OperatorKind.Select, OperatorKind.Where],
        [OperatorKind.Select, OperatorKind.Select],
        [OperatorKind.Select, OperatorKind.Skip],
        [OperatorKind.Select, OperatorKind.Take],
    ];

    private static readonly OperatorKind[][] Continued =
    [
        [OperatorKind.Select, OperatorKind.Take],
        [OperatorKind.Select, OperatorKind.Append],
        [OperatorKind.Select, OperatorKind.Prepend],
    ];

    private static readonly TerminalKind[] Raising =
    [
        TerminalKind.CountPredicate, TerminalKind.AnyPredicate, TerminalKind.AllPredicate, TerminalKind.FirstPredicate,
        TerminalKind.LastPredicate, TerminalKind.SinglePredicate, TerminalKind.Contains, TerminalKind.ToHashSet,
        TerminalKind.ToDictionary, TerminalKind.Aggregate, TerminalKind.AggregateSeed,
        TerminalKind.AggregateSelector, TerminalKind.ElementAt, TerminalKind.First, TerminalKind.Last,
        TerminalKind.Single, TerminalKind.ToList,
    ];

    public static List<Shape> All() =>
    [
        .. SpelledShapes.Over(Open, Indexed,
            [TerminalKind.Count, TerminalKind.ToList, TerminalKind.ToArray, TerminalKind.First,
                TerminalKind.AnyPredicate]),
        .. SpelledShapes.Over(Open, Folded, [TerminalKind.AggregateSeed, TerminalKind.AggregateSelector]),
        .. SpelledShapes.Over(Closed, [[OperatorKind.Select]], Raising),
        .. SpelledShapes.Over(Closed, [[OperatorKind.Where, OperatorKind.Select]],
            [TerminalKind.CountPredicate, TerminalKind.FirstPredicate, TerminalKind.LastPredicate,
                TerminalKind.SinglePredicate, TerminalKind.Aggregate, TerminalKind.AggregateSeed]),
        .. SpelledShapes.Over(Closed, [[OperatorKind.Select, OperatorKind.Select]],
            [TerminalKind.Min, TerminalKind.Max, TerminalKind.Sum]),
        .. SpelledShapes.Over(Closed, Continued,
            [TerminalKind.FirstPredicate, TerminalKind.CountPredicate, TerminalKind.ToList, TerminalKind.Aggregate]),
    ];
}
