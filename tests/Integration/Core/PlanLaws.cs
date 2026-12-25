using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// The laws the interpreter runs by; a mutant is the honest record with one of them replaced by a wrong one.
internal sealed record PlanLaws
{
    public static PlanLaws Honest { get; } = new();

    // What the stages and the source of the core say about the loop: the answer the renderer gets.
    public Func<PlanSegment, Capabilities> Capabilities { get; init; } =
        segment => new LoopDriver(segment).Capabilities;

    public Func<StageNode, string> ParamName { get; init; } = node => node.Lambda.ParamName;

    public bool ChecksAtTheLink { get; init; } = true;

    public bool ElementByElement { get; init; } = true;

    public bool WalksAKnownCount { get; init; } = true;

    public bool SharesTheEmptyArray { get; init; } = true;
}
