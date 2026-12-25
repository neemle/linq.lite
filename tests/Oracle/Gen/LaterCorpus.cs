using LinqLite.Emit;

namespace LinqLite.Oracle;

// The sources of the later family; a null source only where the parameter that takes it is named source.
internal static class LaterCorpus
{
    private static readonly int[] Values = [3, -2, 7, 0, 5];

    private static readonly OperatorKind[] NamedOtherwise =
    [
        OperatorKind.Union, OperatorKind.UnionBy, OperatorKind.Except, OperatorKind.ExceptBy,
        OperatorKind.Intersect, OperatorKind.IntersectBy, OperatorKind.Zip, OperatorKind.ZipSelector,
        OperatorKind.Join, OperatorKind.LeftJoin, OperatorKind.RightJoin, OperatorKind.GroupJoin,
    ];

    private static readonly IReadOnlyList<CorpusEntry> Always =
    [
        new CorpusEntry("n0", [], string.Empty, Situation.Empty),
        new CorpusEntry("n1", [3], string.Empty, Situation.One),
        new CorpusEntry("n5", Values, string.Empty, Situation.Many),
        new CorpusEntry("repeated", [3, 5, 3, 5, 3], string.Empty, Situation.NoMatch),
        new CorpusEntry("throwKey", Values, "selectorThrowsOn: -2", Situation.SelectorThrows),
        new CorpusEntry("throwTest", Values, "predicateThrowsOn: 7", Situation.PredicateThrows),
    ];

    public static IReadOnlyList<CorpusEntry> Of(Shape shape) =>
    [
        .. Always,
        .. NamedOtherwise.Contains(shape.Operators[0])
            ? []
            : new[] { new CorpusEntry("nullSource", null, string.Empty, Situation.NullSource) },
        .. shape.Operators[0] == OperatorKind.Where
            ? new[] { new CorpusEntry("nullPredicate", Values, string.Empty, Situation.NullPredicate) }
            : [],
        .. shape.Operators[0] == OperatorKind.Select
            ? new[] { new CorpusEntry("nullSelector", Values, string.Empty, Situation.NullSelector) }
            : [],
    ];
}
