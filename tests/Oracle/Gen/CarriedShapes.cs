using LinqLite.Emit;

namespace LinqLite.Oracle;

// Carried and anonymous types (LINQ-433 to 436 and 438): as elements, behind a Select, hidden, and in a seeded fold.
internal static class CarriedShapes
{
    private static readonly OperatorKind[][] Filtered = [[OperatorKind.Where]];

    private static readonly OperatorKind[][] Cut =
    [
        [OperatorKind.Skip],
        [OperatorKind.Take],
        [OperatorKind.Where, OperatorKind.Skip],
        [OperatorKind.Take, OperatorKind.Where],
    ];

    private static readonly OperatorKind[][] Selected =
    [
        [OperatorKind.Select],
        [OperatorKind.Where, OperatorKind.Select],
        [OperatorKind.Select, OperatorKind.Where],
    ];

    private static readonly OperatorKind[][] Hidden =
    [
        [OperatorKind.Select, OperatorKind.Select],
        [OperatorKind.Select, OperatorKind.Where, OperatorKind.Select],
    ];

    private static readonly OperatorKind[][] Folded =
    [
        [OperatorKind.Select],
        [OperatorKind.Select, OperatorKind.Where],
        [OperatorKind.Select, OperatorKind.Skip],
    ];

    private static readonly TerminalKind[] Elements =
    [
        TerminalKind.Count, TerminalKind.CountPredicate, TerminalKind.Any, TerminalKind.AnyPredicate,
        TerminalKind.AllPredicate, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.FirstPredicate,
        TerminalKind.FirstOrDefaultPredicate, TerminalKind.Last, TerminalKind.LastOrDefault,
        TerminalKind.LastPredicate, TerminalKind.LastOrDefaultPredicate, TerminalKind.Single,
        TerminalKind.SingleOrDefault, TerminalKind.SinglePredicate, TerminalKind.SingleOrDefaultPredicate,
        TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault, TerminalKind.Contains, TerminalKind.ToList,
        TerminalKind.ToArray, TerminalKind.ToHashSet, TerminalKind.ToDictionary, TerminalKind.ToDictionaryElements,
        TerminalKind.SequenceEqual, TerminalKind.Aggregate, TerminalKind.AggregateSeed,
        TerminalKind.AggregateSelector,
    ];

    private static readonly TerminalKind[] Sampled =
    [
        TerminalKind.CountPredicate, TerminalKind.FirstPredicate, TerminalKind.Contains, TerminalKind.ToList,
        TerminalKind.ToHashSet, TerminalKind.ToDictionary, TerminalKind.SequenceEqual,
    ];

    private static readonly TerminalKind[] Stored =
    [
        TerminalKind.ToList, TerminalKind.Count, TerminalKind.First, TerminalKind.Contains, TerminalKind.ToHashSet,
        TerminalKind.ToDictionary, TerminalKind.SequenceEqual,
    ];

    private static readonly TerminalKind[] Narrowed =
        [TerminalKind.ToList, TerminalKind.Sum, TerminalKind.Min, TerminalKind.First, TerminalKind.Count];

    private static readonly TerminalKind[] Seeded = [TerminalKind.AggregateSeed, TerminalKind.AggregateSelector];

    public static List<Shape> All() =>
    [
        .. Whole(CarriedKinds.Anonymous),
        .. Behind(CarriedKinds.Written),
        .. CarriedKinds.Unfound.SelectMany(Sample),
        .. SpelledShapes.Over(
            CarriedKinds.RefStruct,
            Filtered,
            [TerminalKind.Count, TerminalKind.ToList, TerminalKind.FirstPredicate]),
        .. SpelledShapes.Over(CarriedKinds.RefStruct, Selected, [TerminalKind.ToList]),
    ];

    private static IEnumerable<Shape> Whole(SpelledKind kind) =>
    [
        .. SpelledShapes.Over(kind, Filtered, Elements),
        .. SpelledShapes.Over(kind, Cut, [TerminalKind.ToList, TerminalKind.Count, TerminalKind.Last]),
        .. Behind(kind),
    ];

    private static IEnumerable<Shape> Behind(SpelledKind kind) =>
    [
        .. SpelledShapes.Over(kind, Selected, Stored),
        .. SpelledShapes.Over(kind, Hidden, Narrowed),
        .. SpelledShapes.Over(kind, Folded, Seeded),
    ];

    private static IEnumerable<Shape> Sample(SpelledKind kind) =>
    [
        .. SpelledShapes.Over(kind, Filtered, [.. Sampled, .. Seeded]),
        .. SpelledShapes.Over(kind, [[OperatorKind.Select]], [TerminalKind.ToList, TerminalKind.First]),
        .. SpelledShapes.Over(kind, [Hidden[0]], [TerminalKind.Sum]),
        .. SpelledShapes.Over(kind, [Folded[0]], Seeded),
    ];
}
