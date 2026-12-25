using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// The laws the interpreter runs by; a mutant is the honest record with one of them replaced by a wrong one.
internal sealed record PlanLaws
{
    public static PlanLaws Honest { get; } = new();

    // What the stages and the source of the core say about the loop: the answer the renderer gets.
    public Func<PlanSegment, Capabilities> Capabilities { get; init; } =
        segment => new LoopDriver(segment).Capabilities;

    // The segment as the frame hands it to the loop: a list goes as the unit table says it is walked.
    public Func<CorePlan, PlanSegment> View { get; init; } = plan => FrameSource.Of(plan).Loop.Segments[0];

    public Func<StageNode, string> ParamName { get; init; } = node => node.Lambda.ParamName;

    public bool ChecksAtTheLink { get; init; } = true;

    public bool ElementByElement { get; init; } = true;

    public bool WalksAKnownCount { get; init; } = true;

    public bool SharesTheEmptyArray { get; init; } = true;

    public bool AnyReadsACheapCount { get; init; } = true;

    public bool TakesAnEmptyListForAnEmptyArray { get; init; }
}
