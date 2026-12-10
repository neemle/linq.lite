internal static class ConcatChecks
{
    internal static readonly (string Name, Action Check)[] All =
    [
        ("the Concat programs equal System.Linq in answer and trace for one operand over every class of operand and "
            + "every content, empty arrays and lists included", () => Equal(1, true)),
        ("the Concat programs equal System.Linq in answer and trace for two operands (nothing but arrays, lists "
            + "and sealed lists, empty ones included)", () => Equal(2, true)),
        ("the Concat programs equal System.Linq in answer and trace for three operands", () => Equal(3, false)),
        ("the Concat programs read a List subclass that re-implements the interface Count through the interface, as "
            + "System.Linq does", () => Equal(2, false, true)),
        ("LongCount over a Concat disposes as ConcatIterator does when a part's disposal, MoveNext or GetEnumerator "
            + "throws", ConcatFailureDifferential.Disposal),
        ("a Concat of counts that overflow throws as System.Linq does, in Count, Any, ToArray and ToList",
            ConcatFailureDifferential.Overflow),
        ("a null first or second operand names the same parameter as System.Linq, in call order",
            ConcatFailureDifferential.Nulls),
        ("two or more null operands name the first of them as System.Linq does: the first operand before the second",
            ConcatFailureDifferential.NullsMany),
        ("rule R1: the operands of a site evaluated in place meet the checks of the calls in front of them as in "
            + "System.Linq: a null or throwing operand stops the later operands from being evaluated",
            StageOrderTests.EqualsLinq),
        ("a flat run of Concat calls beyond the old limit equals System.Linq in answer and order, up to the bound",
            ConcatRunDifferential.LongRunEqualsLinq),
        ("R2 and R3: a Where or Select lead in front of a Concat answers Count, Any, First, Last, ElementAt and "
            + "Contains as System.Linq does, in answer and in the calls of the lambdas and the sources",
            ConcatLeadDifferential.EqualsLinq),
        ("a run of Concat calls is refused from the limit on and accepted below it, at the rule itself",
            ConcatLimitTests.Boundary),
        ("a run of operands that run code is refused from its own, lower limit on and accepted below it",
            ConcatLimitTests.StagedBoundary),
        ("the operands of a staged chain count toward its limit whatever the operator that takes them",
            ConcatLimitTests.StagedBoundaryOfEveryOperator),
    ];

    private static void Equal(int operands, bool wide, bool derived = false)
    {
        var found = ConcatDifferential.Mismatches(operands, wide, out var compiled, derived);
        var text = string.Join(Environment.NewLine, found);
        Harness.Require(found.Count == 0, found.Count + " differences: " + Environment.NewLine + text);
        Harness.Require(compiled > 0, "no Concat plan was compiled");
    }
}
