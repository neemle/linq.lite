using System.Collections.Generic;

namespace LinqLite.Emit.Core;

// System.Linq runs the selector also where it only counts, so a known count now costs a walk.
internal sealed class SelectStage : IStage
{
    public OperatorKind Operator => OperatorKind.Select;

    public EmptyAnswer OnEmptyArray => EmptyAnswer.AnswersEmpty;

    public bool Takes(IReadOnlyList<ArgumentKind> arguments) =>
        arguments.Count == 1 && arguments[0] == ArgumentKind.Delegate;

    public string? Returns(string input, string output) => null;

    public Capabilities After(Capabilities before) => before with
    {
        Count = before.Count == CountCost.Free ? CountCost.Walk : before.Count,
        Gather = Gather.Exact,
    };

    public void Step(StageNode node, LoopBody body) =>
        body.Map(TypeText.Parse(node.Output), "value" + node.Link, body.Apply(node));
}
