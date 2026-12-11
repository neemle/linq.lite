using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record FamilySelection(ChainFamily Family, int Total, int Cap, IReadOnlyList<Shape> Shapes)
{
    public string Mode => Shapes.Count < Total ? "sample" : "all";

    public string Line => "mode: " + Family + " " + Mode + " " + Shapes.Count + " of " + Total + " (cap " + Cap + ", seed " + Sampling.Seed + ")";
}

internal static class FamilySelections
{
    public static IReadOnlyList<FamilySelection> All(int cap, IReadOnlyList<Shape> table) =>
    [
        Length(ChainFamily.Length3, 3, cap, table),
        Length(ChainFamily.Length4, 4, cap, table),
        Bare(cap, table),
    ];

    private static FamilySelection Length(ChainFamily family, int length, int cap, IReadOnlyList<Shape> table) =>
        Select(family, Space(length, table), cap);

    private static FamilySelection Bare(int cap, IReadOnlyList<Shape> table) => Select(ChainFamily.Bare, Space(0, table), cap);

    private static FamilySelection Select(ChainFamily family, IReadOnlyList<Shape> space, int cap) =>
        new(family, space.Count, cap, Sampling.Pick(space, cap, Sampling.Seed));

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
