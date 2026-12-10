internal static class ConcatChecks
{
    internal static readonly (string Name, Action Check)[] All =
    [
        ..ConcatCastTests.All,
        ..ConcatLazyTests.All,
        ..ConcatScalingTests.All,
        ..ConcatBoundaryTests.All,
        ("a read of a local, a constant or a reference conversion of a local needs no stage, an operand that runs code "
            + "does",
            PlanTests.ReadsNeedNoStage),
        ("an operand that runs code is not plain, in a Concat, an Append, a Prepend and a DefaultIfEmpty",
            PlanTests.CallOperandsAreNotPlain),
        ("a run of operands that run code is refused from its own limit on and read below it",
            PlanTests.StagedRunLimit),
        ("operands with no effect and no conversion share the stages that the order needs: a stage for each four "
            + "operands at most, five parameters with its state", PlanTests.PlainOperandsJoinTheStage),
        ("a plain run that would take more than five parameters is one argument, an array of its operands in order; "
            + "a run that fits, and a staged run, are not", PlanTests.PlainRunIsOneArgument),
        ("the operands of a run of another static type than the element type (covariant arrays and Lists) are refused, "
            + "a List subclass is one operand of the array like any other",
            PlanTests.RunOperandsOfOtherStaticTypesAreNotPacked),
        ("a delegate that runs code where the helper is called, and named arguments out of order, are refused where "
            + "the stages need them", PlanTests.StagedRefusals),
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
        ("a run of Concat calls at the limit is out of scope for the plan reader, one call fewer is read",
            ConcatRunTests.RunLimit),
        ("a run of thousands of Concat calls is refused in bounded time",
            ConcatRunTests.RunTime),
        ("the walk of a long chain visits exactly the limit of Concat calls and stops",
            ConcatRunTests.RunWalkStopsAtTheLimit),
        ("a run of Concat calls at the limit of the static form is refused, one call fewer is read",
            ConcatRunTests.RunLimitStatic),
        ("Concat calls inside a lambda do not count toward the chain around it",
            ConcatRunTests.RunLimitNested),
        ("a type of a referenced assembly with the name of EqualityComparer is not the framework comparer",
            ReferencedComparerTests.ReferencedLookAlike),
        ("a type of a referenced assembly signed with the public key of the framework is not the framework comparer",
            ReferencedComparerTests.ReferencedSignedLookAlike),
        ("the default comparer of the framework moves when its reference carries the alias global and another one",
            ReferencedComparerTests.FrameworkUnderTwoAliases),
        ("the default comparers of the framework move, with a library of an extern alias in the build",
            ReferencedComparerTests.FrameworkComparers),
    ];
}
