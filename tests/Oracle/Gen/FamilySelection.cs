using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record FamilySelection(ChainFamily Family, int Total, int Cap, IReadOnlyList<Shape> Shapes)
{
    public string Mode => Shapes.Count < Total ? "sample" : "all";

    public string Line => "mode: " + Family + " " + Mode + " " + Shapes.Count + " of " + Total + " (cap " + Cap + ", seed " + Sampling.Seed + ")";

    public bool Applies(CorpusEntry entry) => entry.Situation != Situation.Overflow || Family is not (ChainFamily.Typed or ChainFamily.Cycle);
}

internal static class FamilySelections
{
    private static readonly (OperatorKind[] Operators, TerminalKind Terminal)[] Outer =
    [
        ([OperatorKind.Where], TerminalKind.Count),
        ([OperatorKind.Select], TerminalKind.Sum),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.ToList),
        ([OperatorKind.Where, OperatorKind.Where], TerminalKind.Count),
        ([OperatorKind.Select, OperatorKind.Select], TerminalKind.ToList),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.Sum),
    ];

    private static readonly (OperatorKind[] Operators, TerminalKind Terminal)[] Inner =
    [
        ([OperatorKind.Where], TerminalKind.Count),
        ([OperatorKind.Select], TerminalKind.Sum),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.ToList),
    ];

    public static IReadOnlyList<FamilySelection> All(int cap, IReadOnlyList<Shape> table) =>
    [
        Select(ChainFamily.Length3, Space(3, table), cap),
        Select(ChainFamily.Length4, Space(4, table), cap),
        Select(ChainFamily.Bare, Space(0, table), cap),
        Select(ChainFamily.Typed, Typed([.. table.DistinctBy(shape => shape.Key)]), cap),
        Select(ChainFamily.Cycle, Cycle([.. table.DistinctBy(shape => shape.Key)]), cap),
        Select(ChainFamily.Twice, Scenario(outer => true, false), cap),
        Select(ChainFamily.Nested, Scenario(outer => true, true), cap),
        Select(ChainFamily.Recursive, Scenario(outer => true, false), cap),
        Select(ChainFamily.Configuring, Scenario(outer => outer.Operators.Length >= 2, false), cap),
    ];

    private static FamilySelection Select(ChainFamily family, IReadOnlyList<Shape> space, int cap) =>
        new(family, space.Count, cap, Sampling.Pick(space, cap, Sampling.Seed));

    private static List<Shape> Typed(IReadOnlyList<Shape> table) =>
    [
        .. Domain.Others.SelectMany(domain => table
            .Where(shape => shape.Terminal != TerminalKind.Sum)
            .Select(shape => shape with { Path = [.. Enumerable.Repeat(domain, shape.Operators.Count + 1)] })),
    ];

    private static List<Shape> Cycle(IReadOnlyList<Shape> table)
    {
        var shapes = new List<Shape>();
        foreach (var start in Domain.Cycle)
        {
            foreach (var shape in table.Where(shape => shape.Operators.Contains(OperatorKind.Select)))
            {
                var path = new List<Domain> { start };
                foreach (var op in shape.Operators)
                {
                    path.Add(op == OperatorKind.Select ? path[^1].Next : path[^1]);
                }

                if (shape.Terminal != TerminalKind.Sum || path[^1] == Domain.Int)
                {
                    shapes.Add(shape with { Path = path });
                }
            }
        }

        return shapes;
    }

    private static List<Shape> Scenario(Func<(OperatorKind[] Operators, TerminalKind Terminal), bool> applies, bool nested)
    {
        var shapes = new List<Shape>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            var index = 0;
            foreach (var outer in Outer.Where(applies))
            {
                var inner = nested ? Inner[outer.Operators[0] == OperatorKind.Select ? 2 : index++ % 2] : default;
                shapes.Add(new Shape(root, outer.Operators, outer.Terminal, null, nested ? new Shape(root, inner.Operators, inner.Terminal) : null));
            }
        }

        return shapes;
    }

    private static List<Shape> Space(int length, IReadOnlyList<Shape> table)
    {
        var known = table.Select(shape => shape.Key).ToHashSet(StringComparer.Ordinal);
        var shapes = new List<Shape>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            foreach (var operators in Sequences(length))
            {
                shapes.AddRange(Enum.GetValues<TerminalKind>().Select(terminal => new Shape(root, operators, terminal)).Where(shape => !known.Contains(shape.Key)));
            }
        }

        return shapes;
    }

    private static IEnumerable<IReadOnlyList<OperatorKind>> Sequences(int length)
    {
        IEnumerable<IReadOnlyList<OperatorKind>> sequences = [[]];
        for (var position = 0; position < length; position++)
        {
            sequences = sequences.SelectMany(prefix => Enum.GetValues<OperatorKind>().Select(op => (IReadOnlyList<OperatorKind>)[.. prefix, op])).ToList();
        }

        return sequences;
    }
}
