using LinqLite.Emit;

namespace LinqLite.Oracle;

// Every terminal right after a Take(Range) over a root and after each link that follows one, and the refused pairs.
internal static class RangeShapes
{
    private const OperatorKind Ranged = OperatorKind.TakeRange;

    private static readonly OperatorKind[][] Answered =
        [[Ranged], [Ranged, OperatorKind.Where], [Ranged, OperatorKind.Select]];

    private static readonly OperatorKind[][] Refused =
    [
        [OperatorKind.Where, Ranged], [Ranged, Ranged], [Ranged, OperatorKind.Skip], [Ranged, OperatorKind.Take],
    ];

    public static List<Shape> All() =>
    [
        .. from root in Enum.GetValues<RootKind>()
           from operators in Answered
           from terminal in Enum.GetValues<TerminalKind>()
           where operators.Length > 1 || terminal != TerminalKind.ToList
           select new Shape(root, operators, terminal),
        .. from root in Enum.GetValues<RootKind>()
           from operators in Refused
           select new Shape(root, operators, TerminalKind.ToList),
    ];
}
