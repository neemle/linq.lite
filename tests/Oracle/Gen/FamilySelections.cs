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
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.CountPredicate),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.AnyPredicate),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.AllPredicate),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.Any),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.First),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.FirstOrDefault),
        ([OperatorKind.Select], TerminalKind.Any),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.Last),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.LastOrDefault),
        ([OperatorKind.Select], TerminalKind.Last),
        ([OperatorKind.Select, OperatorKind.Where], TerminalKind.Last),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.FirstPredicate),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.FirstOrDefaultPredicate),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.LastPredicate),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.LastOrDefaultPredicate),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.Single),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.SingleOrDefault),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.SinglePredicate),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.SingleOrDefaultPredicate),
        ([OperatorKind.Select], TerminalKind.Single),
        ([OperatorKind.Select, OperatorKind.Where], TerminalKind.LastPredicate),
        ([OperatorKind.Select, OperatorKind.Where], TerminalKind.Single),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.ElementAt),
        ([OperatorKind.Select], TerminalKind.ElementAtOrDefault),
        ([OperatorKind.Select, OperatorKind.Where], TerminalKind.ElementAt),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.Contains),
        ([OperatorKind.Select, OperatorKind.Where], TerminalKind.Contains),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.Min),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.Max),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.Aggregate),
        ([OperatorKind.Select], TerminalKind.Aggregate),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.AggregateSeed),
        ([OperatorKind.Select, OperatorKind.Where], TerminalKind.AggregateSelector),
    ];

    private static readonly (OperatorKind[] Operators, TerminalKind Terminal)[] Inner =
    [
        ([OperatorKind.Where], TerminalKind.Count),
        ([OperatorKind.Select], TerminalKind.Sum),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.ToList),
    ];

    public static IReadOnlyList<FamilySelection> All(IReadOnlyList<Shape> table)
    {
        var distinct = table.DistinctBy(shape => shape.Key).ToList();
        return
        [
            Covering(ChainFamily.Length3, Space(3, table)),
            Covering(ChainFamily.Length4, Space(4, table)),
            Covering(ChainFamily.Length5, Space(5, table)),
            Derived(ChainFamily.Reach4, Reach(4, CorpusRoots.All)),
            Derived(ChainFamily.Reach5, Reach(5, CorpusRoots.All)),
            Fixed(ChainFamily.Bare, Bare(table)),
            Derived(ChainFamily.Typed, Typed(distinct)),
            Derived(ChainFamily.Cycle, Cycle(distinct, Domain.Cycle)),
            Fixed(ChainFamily.Distinct, OutsideShapes.Distinct()),
            Fixed(ChainFamily.Twice, Scenario(outer => true, false)),
            Fixed(ChainFamily.Nested, Scenario(outer => true, true)),
            Fixed(ChainFamily.Recursive, Scenario(outer => true, false)),
            Fixed(ChainFamily.Configuring, Scenario(outer => outer.Operators.Length >= 2, false)),
            Fixed(ChainFamily.DeepSkips, CountShapes.Deep()),
            Fixed(ChainFamily.WrapperRefusals, WrapperShapes.Refused()),
            Fixed(ChainFamily.Ranges, RangeShapes.All()),
            Fixed(ChainFamily.WrapperOrders, WrapperShapes.Orders()),
            Fixed(ChainFamily.Generated, RootShapes.All()),
            Fixed(ChainFamily.Later, LaterShapes.All()),
            Fixed(ChainFamily.Carried, CarriedShapes.All()),
            Fixed(ChainFamily.Generic, GenericShapes.All()),
            Fixed(ChainFamily.Proven, ProvenShapes.All()),
            Fixed(ChainFamily.Walked, WalkedShapes.All()),
            Fixed(ChainFamily.Short, ShortShapes.All()),
        ];
    }

    internal static FamilySelection Derived(ChainFamily family, IReadOnlyList<Shape> space)
    {
        var written = Written(space);
        if (written.Count != space.Count)
        {
            throw new FamilyNotWholeException(family.ToString(), written.Count, space.Count);
        }

        return new FamilySelection(family, space.Count, written, true);
    }

    private static FamilySelection Covering(ChainFamily family, IReadOnlyList<Shape> space)
    {
        var whole = Derived(family, space);
        return whole with { Shapes = [.. whole.Shapes.Where(LinkCover.Writes)] };
    }

    private static IReadOnlyList<Shape> Written(IReadOnlyList<Shape> space) =>
        [.. space.DistinctBy(shape => shape.Key)];

    private static FamilySelection Fixed(ChainFamily family, IReadOnlyList<Shape> space) =>
        new(family, space.Count, space, false);

    private static IReadOnlyList<Shape> Bare(IReadOnlyList<Shape> table) =>
        [.. Space(0, table).Where(shape => shape.Terminal != TerminalKind.Contains && !IsNoLinqCall(shape))];

    private static bool IsNoLinqCall(Shape shape) => IsListToArray(shape) || IsSpanCall(shape);

    private static bool IsListToArray(Shape shape) =>
        shape.Root == RootKind.List && shape.Terminal == TerminalKind.ToArray;

    private static bool IsSpanCall(Shape shape) =>
        shape.Root == RootKind.Array
        && shape.Terminal is TerminalKind.Min or TerminalKind.Max
        && typeof(MemoryExtensions).GetMethods().Any(method => method.Name == shape.Terminal.ToString());

    internal static List<Shape> Typed(IReadOnlyList<Shape> table) =>
    [
        .. Domain.Others.SelectMany(domain => table
            .Where(shape => !TerminalForms.OverInt(shape.Terminal) && WrapperShapes.IsTyped(shape))
            .Select(shape => shape with { Path = [.. Enumerable.Repeat(domain, shape.Operators.Count + 1)] })),
    ];

    internal static List<Shape> Cycle(IReadOnlyList<Shape> table, IEnumerable<Domain> starts)
    {
        var shapes = new List<Shape>();
        foreach (var start in starts)
        {
            foreach (var shape in table.Where(shape =>
                shape.Operators.Any(OperatorTraits.Maps) && WrapperShapes.IsCycled(shape, start)))
            {
                var path = new List<Domain> { start };
                foreach (var op in shape.Operators)
                {
                    path.Add(OperatorTraits.Maps(op) ? path[^1].Next : path[^1]);
                }

                if (!TerminalForms.OverInt(shape.Terminal) || path[^1] == Domain.Int)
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
        foreach (var root in CorpusRoots.All)
        {
            var index = 0;
            foreach (var outer in Outer.Where(applies))
            {
                var inner = nested ? Inner[OperatorTraits.Maps(outer.Operators[0]) ? 2 : index++ % 2] : default;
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
        foreach (var root in CorpusRoots.All)
        {
            foreach (var operators in Sequences(length))
            {
                shapes.AddRange(TerminalForms.Tabled
                    .SelectMany(terminal => new Shape(root, operators, terminal).OverOperands())
                    .Where(shape => !known.Contains(shape.Key)));
            }
        }

        return shapes;
    }

    private static IEnumerable<IReadOnlyList<OperatorKind>> Sequences(int length) =>
        Sequences(length, [.. LinkCover.Operators(length)]);

    internal static IEnumerable<IReadOnlyList<OperatorKind>> Sequences(int length, OperatorKind[] operators)
    {
        IEnumerable<IReadOnlyList<OperatorKind>> sequences = [[]];
        for (var position = 0; position < length; position++)
        {
            sequences = sequences.SelectMany(prefix => operators.Select(op => Followed(prefix, op))).ToList();
        }

        return sequences;
    }

    private static IReadOnlyList<OperatorKind> Followed(IReadOnlyList<OperatorKind> prefix, OperatorKind op) =>
        [.. prefix, op];

    internal static List<Shape> Reach(int length, IReadOnlyList<RootKind> roots) =>
    [
        .. from root in roots
           from row in StatePaths.Rows(root)
           from op in CorpusOperators.All
           let next = row.Next(op)
           where next is not null
           let prefix = First(root, row, length - 1)
           where prefix is not null
           let operators = Followed(prefix, op)
           where operators.Any(ArgumentSlots.Holds) && !operators.Any(WrapperShapes.Adds)
           from terminal in TerminalForms.Tabled
           where next?.Answer(terminal) is not null
           from shape in new Shape(root, operators, terminal).OverOperands()
           select shape,
    ];

    private static IReadOnlyList<OperatorKind>? First(RootKind root, UnitState row, int length) =>
        Sequences(length, CorpusOperators.All).FirstOrDefault(sequence =>
            sequence.Aggregate<OperatorKind, UnitState?>(UnitTable.Start(root), (state, op) => state?.Next(op))
                is { } reached
            && reached.Row == row.Row);
}
