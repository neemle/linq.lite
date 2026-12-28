using System.Linq;

namespace LinqLite.Emit.Core;

// One fused loop, closed by a barrier; Parts stand in walk order, before the source by falling link.
internal sealed record PlanSegment(
    SourceNode Source,
    EquatableArray<StageNode> Stages,
    BarrierNode? Barrier = null,
    EquatableArray<int> Window = default,
    EquatableArray<int> Elided = default,
    bool FromEnd = false)
{
    public EquatableArray<SegmentPart> Parts { get; init; }

    public string Element => Stages.Length == 0 ? Source.Element : Stages[Stages.Length - 1].Output;

    public LinkNode[] Links => Barrier is null ? [.. Stages] : [.. Stages, Barrier, .. Barrier.Absorbed];

    public Capabilities Entering(Capabilities source) => source with
    {
        Window = Window,
        Elided = Elided,
        Order = FromEnd ? ElementOrder.Reversed : source.Order,
    };
}
