using LinqLite.Emit;

namespace LinqLite.Oracle;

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

    public static IReadOnlyList<FamilySelection> All(IReadOnlyList<Shape> table, int? cap = null)
    {
        var distinct = table.DistinctBy(shape => shape.Key).ToList();
        return
        [
            Sampled(ChainFamily.Length3, Space(3, table), cap ?? FamilyCaps.Length3),
            Sampled(ChainFamily.Length4, Space(4, table), cap ?? FamilyCaps.Length4),
            Sampled(ChainFamily.Length5, Space(5, table), cap ?? FamilyCaps.Length5),
            Fixed(ChainFamily.Bare, Space(0, table)),
            Sampled(ChainFamily.Typed, Typed(distinct), cap ?? FamilyCaps.Typed),
            Sampled(ChainFamily.Cycle, Cycle(distinct), cap ?? FamilyCaps.Cycle),
            Fixed(ChainFamily.Distinct, OutsideShapes.Distinct()),
            Fixed(ChainFamily.ToArray, OutsideShapes.ToArray()),
            Fixed(ChainFamily.Twice, Scenario(outer => true, false)),
            Fixed(ChainFamily.Nested, Scenario(outer => true, true)),
            Fixed(ChainFamily.Recursive, Scenario(outer => true, false)),
            Fixed(ChainFamily.Configuring, Scenario(outer => outer.Operators.Length >= 2, false)),
        ];
    }

    private static FamilySelection Sampled(ChainFamily family, IReadOnlyList<Shape> space, int cap)
    {
        var stratum = Strata.For(family);
        try
        {
            var picked = Sampling.Stratified(space, stratum, cap, Sampling.Seed);
            return new FamilySelection(family, space.Count, cap, picked, space.Select(stratum).Distinct().Count());
        }
        catch (SamplingException e)
        {
            throw new SamplingException(family + ": " + e.Message + "; raise FamilyCaps." + family);
        }
    }

    private static FamilySelection Fixed(ChainFamily family, IReadOnlyList<Shape> space) =>
        new(family, space.Count, null, space);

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

    private static List<Shape> Scenario(
        Func<(OperatorKind[] Operators, TerminalKind Terminal), bool> applies,
        bool nested)
    {
        var shapes = new List<Shape>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            var index = 0;
            foreach (var outer in Outer.Where(applies))
            {
                var inner = nested ? Inner[outer.Operators[0] == OperatorKind.Select ? 2 : index++ % 2] : default;
                var around = nested ? new Shape(root, inner.Operators, inner.Terminal) : null;
                shapes.Add(new Shape(root, outer.Operators, outer.Terminal, null, around));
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
                shapes.AddRange(Enum.GetValues<TerminalKind>()
                    .Select(terminal => new Shape(root, operators, terminal))
                    .Where(shape => !known.Contains(shape.Key)));
            }
        }

        return shapes;
    }

    private static IEnumerable<IReadOnlyList<OperatorKind>> Extend(IReadOnlyList<OperatorKind> prefix) =>
        Enum.GetValues<OperatorKind>().Select(op => (IReadOnlyList<OperatorKind>)[.. prefix, op]);

    private static IEnumerable<IReadOnlyList<OperatorKind>> Sequences(int length)
    {
        IEnumerable<IReadOnlyList<OperatorKind>> sequences = [[]];
        for (var position = 0; position < length; position++)
        {
            sequences = sequences.SelectMany(Extend).ToList();
        }

        return sequences;
    }
}
