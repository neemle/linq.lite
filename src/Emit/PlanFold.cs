using System.Collections.Generic;

namespace LinqLite.Emit;

// What the operators of a plan fold to, computed once and shared by every carrier of its layout.
internal sealed class PlanFold
{
    private readonly RootKind _root;
    private readonly UnitLinks _links;
    private readonly UnitEdge?[] _edges;
    private SkipTree? _deadSkips;

    public PlanFold(ChainPlan plan)
    {
        _root = plan.Root;
        _links = UnitLinks.Of(plan.Stages, plan.Terminal.Viewed);
        _edges = new UnitEdge?[plan.Stages.Length];
        Groups = PartitionGroup.Of(plan);
        UnitState? state = UnitTable.Start(plan.Root);
        for (var stage = 0; stage < _edges.Length; stage++)
        {
            _edges[stage] = state is null ? null : _links.Edge(state, stage);
            state = _edges[stage]?.Next;
        }

        var read = state is null ? null : _links.Read(state, _links.Count);
        State = read?.Answer(plan.Terminal.Kind) is null ? null : read;
    }

    public IReadOnlyList<PartitionGroup> Groups { get; }

    public UnitState? State { get; }

    public SkipTree DeadSkips => _deadSkips ??= SkipTree.Of(_root, _links);

    public UnitState? Without(IEnumerable<int> kept, TerminalKind terminal) =>
        UnitTable.Walk(_root, _links.Keep(kept), terminal).State;

    public UnitEdge? EdgeAt(int stage) => _edges[stage];
}
