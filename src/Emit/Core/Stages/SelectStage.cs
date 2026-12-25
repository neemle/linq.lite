namespace LinqLite.Emit.Core;

// System.Linq runs the selector also where it only counts, so a known count now costs a walk.
internal sealed class SelectStage : IStage
{
    public OperatorKind Operator => OperatorKind.Select;

    public Capabilities After(Capabilities before) =>
        before.Count == CountCost.Free ? before with { Count = CountCost.Walk } : before;

    public void Step(StageNode node, LoopBody body) =>
        body.Map(TypeText.Parse(node.Output), "value" + node.Link, body.Apply(node));
}
