using LinqLite.Emit;

namespace LinqLite.Oracle;

// Over a generated root: every sequence of links the table holds with every terminal, and the states in every type.
internal static class RootShapes
{
    private const int Longest = 5;

    private const int LongestCounted = 3;

    private static readonly OperatorKind[] Wrappers =
        [OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Concat];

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
            .Concat(RootTraits.Generators.SelectMany(Wrapped))
            .Concat(Concatenated())
            .DistinctBy(shape => shape.Key),
    ];

    // Every wrapper over every state of the table with every terminal; over the bare root also each pair of wrappers
    // and a lambda link on either side, which is where the order of the segments shows.
    private static IEnumerable<Shape> Wrapped(RootKind root)
    {
        var paths = StatePaths.From(UnitTable.Start(root));
        var after = from state in StatePaths.Rows(root)
                    from wrapper in Wrappers
                    from terminal in Enum.GetValues<TerminalKind>()
                    select new Shape(root, [.. paths[state], wrapper], terminal);
        var paired = from first in Wrappers
                     from second in Wrappers
                     from terminal in new[] { TerminalKind.Count, TerminalKind.ToList, TerminalKind.ElementAt }
                     select new Shape(root, [first, second], terminal);
        var mapped = from wrapper in Wrappers
                     from lambda in new[] { OperatorKind.Where, OperatorKind.Select }
                     from operators in new OperatorKind[][] { [wrapper, lambda], [lambda, wrapper, lambda] }
                     from terminal in Enum.GetValues<TerminalKind>()
                     select new Shape(root, operators, terminal);
        return after.Concat(paired).Concat(mapped)
            .SelectMany(shape => shape.OverOperands())
            .Where(shape => shape.Accepted);
    }

    // A Range or Repeat call as the operand: after every kind of root with every terminal, and beside each link that
    // may stand next to it, an operand of each kind after it.
    private static IEnumerable<Shape> Concatenated()
    {
        RootKind[] roots = [.. RootTraits.Collections, .. RootTraits.Generators];
        OperatorKind[] beside = [OperatorKind.Where, OperatorKind.Select, OperatorKind.Append, OperatorKind.Prepend];
        var alone = from root in roots
                    from operand in RootTraits.Generators
                    from terminal in Enum.GetValues<TerminalKind>()
                    select new Shape(root, [OperatorKind.Concat], terminal, Operands: [operand]);
        var paired = from root in roots
                     from operand in RootTraits.Generators
                     from link in beside
                     from operators in new OperatorKind[][] { [link, OperatorKind.Concat], [OperatorKind.Concat, link] }
                     from terminal in new[] { TerminalKind.Count, TerminalKind.ToList, TerminalKind.ElementAt }
                     select new Shape(root, operators, terminal, Operands: [operand]);
        var twice = from root in roots
                    from first in RootTraits.Generators.Append(RootKind.Array)
                    from second in RootTraits.Generators.Append(RootKind.List)
                    from terminal in new[] { TerminalKind.Count, TerminalKind.ToArray, TerminalKind.Last }
                    select new Shape(
                        root, [OperatorKind.Concat, OperatorKind.Concat], terminal, Operands: [first, second]);
        return alone.Concat(paired).Concat(twice).Where(shape => shape.Accepted);
    }

    private static IEnumerable<Shape> Sequences(RootKind root) =>
        from length in Enumerable.Range(0, Longest + 1)
        from operators in FamilySelections.Sequences(length, Operators(length))
        from terminal in Enum.GetValues<TerminalKind>()
        let shape = new Shape(root, operators, terminal)
        where shape.Accepted
        select shape;

    // A wrapper is not crossed with the sequences: Wrapped writes it beside every state.
    private static OperatorKind[] Operators(int length) =>
    [
        .. Enum.GetValues<OperatorKind>().Where(op => !WrapperShapes.Adds(op)
            && (length <= LongestCounted || !ArgumentSlots.Holds(op))),
    ];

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

        return [.. shapes.SelectMany(shape => shape.OverOperands()).DistinctBy(shape => shape.Key)];
    }
}
