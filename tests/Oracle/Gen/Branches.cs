using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class Branches
{
    public static readonly Situation[] Sources = [Situation.Empty, Situation.One, Situation.Many];

    public static string Terminal(
        UnitState state,
        TerminalKind terminal,
        TerminalEmission emission,
        IEnumerable<OperatorKind> operators,
        Situation source) =>
        state.Name + "." + terminal + " " + Form(emission, operators) + " over " + source;

    public static string Argument(RootKind root, OperatorKind op, bool first) =>
        "null argument of " + op + " at " + (first ? "the first stage" : "a later stage") + " of the " + root + " root";

    public static string NullSource(RootKind root, OperatorKind first) =>
        "null source before the first " + first + " of the " + root + " root";

    public static string Intercepted(ChainFamily family, Shape shape, Situation source) =>
        family + " chain " + shape.Label + " of the " + shape.Root + " root over " + source;

    public static string Refused(Shape shape, FoldResult fold) =>
        "refused chain " + shape.Text + " of the " + shape.Root + " root: " + fold.Refusal
        + " at link " + shape.LinkName(fold.FailingLink);

    public static string NullAt(RootKind root, OperatorKind op, int link) =>
        "null argument of " + op + " at link " + link + " of a chain over the " + root + " root";

    public static string TableOverflowTail(UnitState state) => state.Name + ".Sum overflows with elements after it";

    public static string OverflowTail(ChainFamily family, Shape shape) =>
        family + " chain " + shape.Label + " of the " + shape.Root + " root overflows with elements after it";

    private static string Form(TerminalEmission emission, IEnumerable<OperatorKind> operators) => emission switch
    {
        TerminalEmission.FusedToList => operators.Contains(OperatorKind.Where) ? "buffered" : "sized",
        _ => "fused",
    };
}
