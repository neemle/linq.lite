internal static class ConcatChecks
{
    internal static readonly (string Name, Action Check)[] All =
    [
        ("plan reader: Concat operands by class, and operands that cannot be evaluated early are refused",
            PlanTests.Concats),
        ("plan reader: later expressions of a chain that move across a Concat call must not throw or convert",
            PlanTests.ConcatMoves),
        ("plan reader: a Concat directly after a terminal in the middle of a chain is the first call of its unit",
            PlanTests.ConcatAfterTerminal),
        ("plan reader: the operand of a Concat that follows a Where or a Select must move across the calls in front",
            PlanTests.ConcatStageMoves),
        ("the planner guard: the arguments after the first Concat must move, whatever the calls in front of it",
            PlanTests.ConcatStepsMove),
    ];
}
