namespace LinqLite.Emit.Core;

// Behind a filter the count is unknown and elements no longer have their positions.
internal sealed class WhereStage : IStage
{
    public OperatorKind Operator => OperatorKind.Where;

    public Capabilities After(Capabilities before) =>
        before with { Count = CountCost.Unknown, Access = AccessKind.Forward };

    public void Step(StageNode node, LoopBody body) => body.Test(body.Apply(node));
}
