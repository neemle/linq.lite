using System.Linq;

namespace LinqLite.Emit.Core;

// What a chain must do, as data: the renderer and a test interpreter read the same record.
internal sealed record CorePlan(EquatableArray<PlanSegment> Segments, SinkNode Sink)
{
    public PlanSegment First => Segments[0];

    public StageNode[] Stages => [.. Segments.SelectMany(segment => segment.Stages)];

    public string Element => Segments[Segments.Length - 1].Element;
}
