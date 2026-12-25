namespace LinqLite.Emit.Core;

// One fused loop. A barrier closes it, and the next segment reads what the barrier collected.
internal sealed record PlanSegment(SourceNode Source, EquatableArray<StageNode> Stages, BarrierNode? Barrier = null)
{
    public string Element => Stages.Length == 0 ? Source.Element : Stages[Stages.Length - 1].Output;
}
