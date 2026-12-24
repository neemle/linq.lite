using LinqLite.Emit;

namespace LinqLite.Oracle;

// Over a generated root: every terminal and every link of each state that stands on the root or one source above it.
internal static class RootShapes
{
    private const int Nested = 1;

    private static readonly Domain[] Elements = [Domain.Text, Domain.Tracked];

    private static readonly OperatorKind[][] Narrowings =
        [[OperatorKind.Skip], [OperatorKind.Take], [OperatorKind.Skip, OperatorKind.Take]];

    public static IReadOnlyList<Shape> All() =>
    [
        .. RootTraits.Generators.SelectMany(Over).Concat(RootTraits.Generators.SelectMany(Narrowed))
            .Concat(Over(RootKind.Repeat).Where(shape => shape.Operators.Count <= Nested).SelectMany(Typed))
            .DistinctBy(shape => shape.Key),
    ];

    private static IEnumerable<Shape> Over(RootKind root)
    {
        var paths = StatePaths.From(UnitTable.Start(root));
        foreach (var state in StatePaths.Rows(root).Where(state => StatePaths.Depth(state) <= Nested))
        {
            foreach (var terminal in Enum.GetValues<TerminalKind>().Where(kind => state.Answer(kind) is not null))
            {
                yield return new Shape(root, paths[state], terminal);
            }

            foreach (var op in Enum.GetValues<OperatorKind>().Where(op => state.Next(op) is not null))
            {
                yield return new Shape(root, [.. paths[state], op], TerminalKind.ToList);
            }
        }
    }

    private static IEnumerable<Shape> Narrowed(RootKind root) =>
        from path in StatePaths.From(UnitTable.Start(root))
        where path.Key.Next(OperatorKind.Skip) == path.Key
        from links in Narrowings
        from terminal in Enum.GetValues<TerminalKind>()
        where path.Key.Answer(terminal) is not null && StatePaths.Depth(path.Key) <= Nested
        select new Shape(root, [.. path.Value, .. links], terminal);

    private static IEnumerable<Shape> Typed(Shape shape) => TerminalForms.OverInt(shape.Terminal)
        ? []
        : Elements.Select(domain =>
            shape with { Path = [.. Enumerable.Repeat(domain, shape.Operators.Count + 1)] });
}
