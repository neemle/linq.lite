using LinqLite.Emit;

namespace LinqLite.Oracle;

// Over a generated root: every terminal and every link of each state that stands on the root or one source above it.
internal static class RootShapes
{
    private const int Nested = 1;

    public static IReadOnlyList<Shape> All() =>
        [.. RootTraits.Generators.SelectMany(Over).DistinctBy(shape => shape.Key)];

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
}
