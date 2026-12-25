namespace LinqLite.Emit.Core;

// One fused loop. A barrier closes it, and the next segment reads what the barrier collected.
internal sealed record PlanSegment(
    SourceNode Source,
    EquatableArray<StageNode> Stages,
    BarrierNode? Barrier = null,
    EquatableArray<int> Window = default,
    EquatableArray<int> Elided = default,
    bool FromEnd = false)
{
    public string Element => Stages.Length == 0 ? Source.Element : Stages[Stages.Length - 1].Output;

    public LinkNode[] Links => Barrier is null ? [.. Stages] : [.. Stages, Barrier];

    public Capabilities Entering(Capabilities source) => source with
    {
        Window = Window,
        Elided = Elided,
        Order = FromEnd ? ElementOrder.Reversed : source.Order,
    };
}
