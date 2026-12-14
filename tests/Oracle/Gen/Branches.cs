using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class Branches
{
    public static readonly Situation[] Sources = [Situation.Empty, Situation.One, Situation.Many];

    private static readonly Dictionary<TerminalEmission, string> Forms = new()
    {
        { TerminalEmission.AnyCheapLength, "cheap length" },
        { TerminalEmission.AnyFirstPass, "first pass" },
        { TerminalEmission.FirstFound, "found" },
        { TerminalEmission.FirstOrDefaultFound, "found or default" },
    };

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

    public static string Refused(Site site) =>
        "refused chain " + site.Text + " of the " + site.Root + " root: " + site.Refusal
        + (site.Link.Length == 0 ? string.Empty : " at link " + site.Link);

    public static string NullTerminal(RootKind root, TerminalKind terminal, int link) =>
        "null predicate of " + terminal + " at link " + link + " of a chain over the " + root + " root";

    public static string TableNullTerminal(UnitState state, TerminalKind terminal) =>
        state.Name + "." + terminal + " with a null predicate";

    public static string NullAt(RootKind root, OperatorKind op, int link) =>
        "null argument of " + op + " at link " + link + " of a chain over the " + root + " root";

    public static string TableOverflowTail(UnitState state) => state.Name + ".Sum overflows with elements after it";

    public static string OverflowTail(ChainFamily family, Shape shape) =>
        family + " chain " + shape.Label + " of the " + shape.Root + " root overflows with elements after it";

    private static string Form(TerminalEmission emission, IEnumerable<OperatorKind> operators) =>
        emission == TerminalEmission.FusedToList
            ? operators.Contains(OperatorKind.Where) ? "buffered" : "sized"
            : Forms.GetValueOrDefault(emission, "fused");
}
