using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class Branches
{
    public static readonly Situation[] Sources = [Situation.Empty, Situation.One, Situation.Many];

    public static string Terminal(UnitState state, TerminalKind terminal, TerminalEmission emission, IEnumerable<OperatorKind> operators, Situation source) =>
        state.Name + "." + terminal + " " + Form(emission, operators) + " over " + source;

    public static string Argument(RootKind root, OperatorKind op, bool first) =>
        "null argument of " + op + " at " + (first ? "the first stage" : "a later stage") + " of the " + root + " root";

    public static string NullSource(RootKind root, OperatorKind first) => "null source before the first " + first + " of the " + root + " root";

    private static string Form(TerminalEmission emission, IEnumerable<OperatorKind> operators) => emission switch
    {
        TerminalEmission.FusedToList => operators.Contains(OperatorKind.Where) ? "buffered" : "sized",
        _ => "fused",
    };
}
