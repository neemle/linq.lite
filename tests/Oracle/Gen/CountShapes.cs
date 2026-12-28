using LinqLite.Emit;

namespace LinqLite.Oracle;

// Chains with more Skips that a count can drop than get a body each: they share bodies between equal answers.
internal static class CountShapes
{
    private const OperatorKind W = OperatorKind.Where;
    private const OperatorKind S = OperatorKind.Select;
    private const OperatorKind K = OperatorKind.Skip;
    private const OperatorKind T = OperatorKind.Take;

    private static readonly OperatorKind[][] Chains =
    [
        [W, K, W, K, W, K],
        [W, S, K, S, K, S, K],
        [W, K, S, K, W, K, S],
        [W, K, S, K, S, T, W, K],
    ];

    public static List<Shape> Deep() =>
    [
        .. from root in CorpusRoots.All
           from operators in Chains.Concat(Selected(root))
           from terminal in TerminalForms.Tabled.Where(kind => !TerminalForms.Builds(kind))
           select new Shape(root, operators, terminal),
    ];

    private static OperatorKind[][] Selected(RootKind root) =>
        root == RootKind.List ? [[S, K, W, K, W, K], [S, K, S, K, W, K, S, K, W]] : [];
}
