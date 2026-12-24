using LinqLite.Emit;

namespace LinqLite.Oracle;

// Over a generated root: every sequence of links the table holds with every terminal, and the states in every type.
internal static class RootShapes
{
    private const int Longest = 5;

    private const int LongestCounted = 3;

    private static readonly IReadOnlyList<Shape> Whole = Written();

    public static IReadOnlyList<Shape> All() => Whole;

    private static IReadOnlyList<Shape> Written() =>
    [
        .. RootTraits.Generators.SelectMany(Sequences)
            .Concat(FamilySelections.Reach(LongestCounted + 1, RootTraits.Generators))
            .Concat(FamilySelections.Reach(Longest, RootTraits.Generators))
            .Concat(FamilySelections.Typed(Table(RootKind.Repeat)))
            .Concat(FamilySelections.Cycle(Table(RootKind.Range), [Domain.Int]))
            .Concat(FamilySelections.Cycle(Table(RootKind.Repeat), Domain.Cycle))
            .DistinctBy(shape => shape.Key),
    ];

    private static IEnumerable<Shape> Sequences(RootKind root) =>
        from length in Enumerable.Range(0, Longest + 1)
        from operators in FamilySelections.Sequences(length, Operators(length))
        from terminal in Enum.GetValues<TerminalKind>()
        let shape = new Shape(root, operators, terminal)
        where shape.Accepted
        select shape;

    private static OperatorKind[] Operators(int length) =>
        [.. Enum.GetValues<OperatorKind>().Where(op => length <= LongestCounted || !ArgumentSlots.Holds(op))];

    private static List<Shape> Table(RootKind root)
    {
        var paths = StatePaths.From(UnitTable.Start(root));
        var shapes = new List<Shape>();
        foreach (var state in StatePaths.Rows(root))
        {
            shapes.AddRange(Enum.GetValues<TerminalKind>().Where(kind => state.Answer(kind) is not null)
                .Select(kind => new Shape(root, paths[state], kind)));
            shapes.AddRange(Enum.GetValues<OperatorKind>().Where(op => state.Next(op) is not null)
                .Select(op => new Shape(root, [.. paths[state], op], TerminalKind.ToList)));
        }

        return [.. shapes.DistinctBy(shape => shape.Key)];
    }
}
