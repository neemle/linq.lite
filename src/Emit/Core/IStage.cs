namespace LinqLite.Emit.Core;

// Takes one element and pushes it on, changed, or not at all. It reads its own node and nothing else of the plan.
internal interface IStage
{
    OperatorKind Operator { get; }

    Capabilities After(Capabilities before);

    void Step(StageNode node, LoopBody body);
}
