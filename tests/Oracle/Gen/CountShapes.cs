using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class CountShapes
{
    private static readonly OperatorKind[] Counts = [OperatorKind.Skip, OperatorKind.Take];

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
        var operators = Enum.GetValues<OperatorKind>().Where(op => !WrapperShapes.Adds(op)).ToList();
        var single = operators.Select(op => new[] { op });
        var pairs = from first in operators
                    from second in operators
                    select new[] { first, second };
        return single.Concat(pairs).Where(chain => chain.Any(ArgumentSlots.Holds))
            .Concat(AfterWhereOverAWindow())
            .Concat(AfterWhereOverASkipTake());
    }

    // A count after a where, and after a where and a select, over a window: no state takes it yet.
    private static IEnumerable<OperatorKind[]> AfterWhereOverAWindow() =>
        from first in Counts
        from last in Counts
        from chain in new OperatorKind[][]
        {
            [first, OperatorKind.Where, last],
            [first, OperatorKind.Where, OperatorKind.Select, last],
        }
        select chain;

    private static IEnumerable<OperatorKind[]> AfterWhereOverASkipTake() =>
        from first in Counts
        from last in Counts
        select new[] { OperatorKind.Where, first, OperatorKind.Where, last };

    private static TerminalKind[] Terminals(int links) =>
        links == 1 ? Enum.GetValues<TerminalKind>() : [TerminalKind.ToList];
}
