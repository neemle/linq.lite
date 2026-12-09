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
        ("the planner guard also checks the operand of a Concat that has a call in front of it",
            PlanTests.ConcatStepsMoveBehindCalls),
        ("a source-declared look-alike of EqualityComparer is not the default comparer of the framework",
            ConcatRunTests.DefaultComparerLookAlike),
        ("a run of 31 or more Concat calls is out of scope for the plan reader, 30 are read",
            ConcatRunTests.RunLimit),
        ("a run of thousands of Concat calls is refused in bounded time",
            ConcatRunTests.RunTime),
        ("the walk of a long chain stops at the limit of Concat calls",
            ConcatRunTests.RunWalkBounded),
        ("a run of 31 or more Concat calls of the static form is refused, 30 are read",
            ConcatRunTests.RunLimitStatic),
        ("Concat calls inside a lambda do not count toward the chain around it",
            ConcatRunTests.RunLimitNested),
        ("a type of a referenced assembly with the name of EqualityComparer is not the framework comparer",
            ReferencedComparerTests.ReferencedLookAlike),
        ("the default comparers of the framework move, with a library of an extern alias in the build",
            ReferencedComparerTests.FrameworkComparers),
    ];
}
