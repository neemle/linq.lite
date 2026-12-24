namespace LinqLite.Emit;

// A link in one effective plan of the chain: a Take(Range) takes its range from the start or from the end.
internal readonly record struct LinkStep(OperatorKind Operator, bool FromEnd = false, bool Viewed = false)
{
    // A join reads its source as it is: the state of the reference does not depend on the element the link reads.
    public static LinkStep Of(Stage stage) =>
        new(stage.Operator, false, stage.Viewed && !OperatorTraits.Joins(stage.Operator));
}
