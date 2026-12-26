using System.Collections.Generic;

namespace LinqLite.Emit.Core;

// Takes one element and pushes it on, changed, or not at all. Returns null: IEnumerable of the output.
internal interface IStage
{
    OperatorKind Operator { get; }

    EmptyAnswer OnEmptyArray { get; }

    bool Takes(IReadOnlyList<ArgumentKind> arguments);

    string? Returns(string input, string output);

    Capabilities After(Capabilities before);

    void Step(StageNode node, LoopBody body);
}
