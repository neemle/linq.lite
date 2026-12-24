using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// What the operators of a plan fold to, computed once and shared by every carrier of its layout.
internal sealed class PlanFold
{
    private readonly ChainPlan _plan;
    private readonly UnitEdge?[] _edges;
    private SkipTree? _deadSkips;

    public PlanFold(ChainPlan plan)
    {
        _plan = plan;
        _edges = new UnitEdge?[plan.Stages.Length];
        Groups = PartitionGroup.Of(plan);
        UnitState? state = UnitTable.Start(plan.Root);
        for (var stage = 0; stage < _edges.Length; stage++)
        {
            _edges[stage] = state?.Edge(plan.Stages[stage].Operator);
            state = _edges[stage]?.Next;
        }

        State = state?.Answer(plan.Terminal.Kind) is null ? null : state;
    }

    public IReadOnlyList<PartitionGroup> Groups { get; }

    public UnitState? State { get; }

    public SkipTree DeadSkips =>
        _deadSkips ??= SkipTree.Of(_plan.Root, [.. _plan.Stages.Select(stage => stage.Operator)]);

    public UnitEdge? EdgeAt(int stage) => _edges[stage];
}
