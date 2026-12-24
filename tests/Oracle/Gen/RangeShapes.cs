using LinqLite.Emit;

namespace LinqLite.Oracle;

// Every chain of one or two links that holds a Take(Range), with every terminal, but for those of the unit table.
internal static class RangeShapes
{
    private const OperatorKind Ranged = OperatorKind.TakeRange;

    public static List<Shape> All()
    {
        var known = ChainWalk.TableShapes().Select(shape => shape.Key).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. from root in Enum.GetValues<RootKind>()
               from operators in Sequences()
               from terminal in Enum.GetValues<TerminalKind>()
               from shape in new Shape(root, operators, terminal).OverOperands()
               where !known.Contains(shape.Key)
               select shape,
        ];
    }

    private static IEnumerable<OperatorKind[]> Sequences()
    {
        yield return [Ranged];
        yield return [Ranged, Ranged];
        foreach (var op in Enum.GetValues<OperatorKind>().Where(op => op != Ranged))
        {
            yield return [op, Ranged];
            yield return [Ranged, op];
        }
    }
}
