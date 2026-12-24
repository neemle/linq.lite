using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class CountShapes
{
    public static List<Shape> Refused() =>
    [
        .. from root in Enum.GetValues<RootKind>()
           from operators in Chains()
           from terminal in Terminals(operators.Length)
           let shape = new Shape(root, operators, terminal)
           where !shape.Fold.Accepted
           select shape,
    ];

    private static IEnumerable<OperatorKind[]> Chains()
    {
        var operators = Enum.GetValues<OperatorKind>()
            .Where(op => !WrapperShapes.Adds(op) && !OperatorTraits.Indexed(op) && op != OperatorKind.TakeRange)
            .ToList();
        var single = operators.Select(op => new[] { op });
        var pairs = from first in operators
                    from second in operators
                    select new[] { first, second };
        return single.Concat(pairs).Where(chain => chain.Any(ArgumentSlots.Holds))
            .Concat(PastTheBound());
    }

    private static IEnumerable<OperatorKind[]> PastTheBound()
    {
        OperatorKind[] twice = [OperatorKind.Where, OperatorKind.Skip, OperatorKind.Where, OperatorKind.Skip];
        yield return [.. twice, OperatorKind.Where, OperatorKind.Skip];
        yield return [OperatorKind.Select, OperatorKind.Skip, .. twice];
    }

    private static TerminalKind[] Terminals(int links) =>
        links == 1 ? Enum.GetValues<TerminalKind>() : [TerminalKind.ToList];
}
