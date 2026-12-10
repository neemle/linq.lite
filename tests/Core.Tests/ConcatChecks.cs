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
        ("flat runs of 31 and 45 Concat calls, and of the plain threshold and twice it, equal System.Linq in answer "
            + "and order",
            ConcatRunDifferential.LongRunEqualsLinq),
        ("R2 and R3: a Where or Select lead in front of a Concat answers Count, Any, First, Last, ElementAt and "
            + "Contains as System.Linq does, in answer and in the calls of the lambdas and the sources",
            ConcatLeadDifferential.EqualsLinq),
        ("an index of int.MinValue behind a Where or Select lead of a Concat is refused as System.Linq refuses it, "
            + "without a count read from the second operand, whatever count the second operand reports",
            ConcatLeadDifferential.NegativeIndexMeetsNoOperand),
        ("Any behind a lead of a Concat reads the count of the second operand when System.Linq does: the checked sum "
            + "of the two counts behind a Select, its overflow, and the fallback of a negative sum",
            ConcatLeadDifferential.AnyReadsTheSecondCount),
        ("a Concat behind a lead answers every terminal it has a rule for as System.Linq does when the second operand "
            + "reports a huge, a counted or a negative size", ConcatLeadDifferential.LyingSecondsEqualLinq),
        ("a Concat behind a lead over a List subclass that reports a huge, a counted or a negative size, or "
            + "re-implements the interface Count, answers as System.Linq does",
            ConcatLeadDifferential.LyingLeadsEqualLinq),
        ("a plain run of Concat calls warns from its threshold on and not below it",
            ChainWarningTests.PlainRun),
        ("the operands of a staged chain count toward its threshold whatever the operator that takes them",
            ChainWarningTests.StagedChainOfEveryOperator),
    ];

    private static void Equal(int operands, bool wide, bool derived = false)
    {
        var found = ConcatDifferential.Mismatches(operands, wide, out var compiled, derived);
        var text = string.Join(Environment.NewLine, found);
        Harness.Require(found.Count == 0, found.Count + " differences: " + Environment.NewLine + text);
        Harness.Require(compiled > 0, "no Concat plan was compiled");
    }
}
