using System.Collections.Generic;

namespace LinqLite.Emit.Core;

// Behind a filter the count is unknown and elements no longer have their positions.
internal sealed class WhereStage : IStage
{
    public OperatorKind Operator => OperatorKind.Where;

    public EmptyAnswer OnEmptyArray => EmptyAnswer.AnswersEmpty;

    public bool Takes(IReadOnlyList<ArgumentKind> arguments) =>
        arguments.Count == 1 && arguments[0] == ArgumentKind.Delegate;

    public string? Returns(string input, string output) => null;

    public Capabilities After(Capabilities before) => before with
    {
        Count = CountCost.Unknown,
        Access = AccessKind.Forward,
        LinqCount = LinqCount.None,
        Gather = Gather.Exact,
    };

    public void Step(StageNode node, LoopBody body) => body.Test(body.Apply(node));
}
