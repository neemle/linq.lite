using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// What the operators of a plan fold to, computed once and shared by every carrier of its layout.
internal sealed class PlanFold
{
    private readonly RootKind _root;
    private readonly LinkStep[] _steps;
    private readonly UnitState?[] _states;
    private SkipTree? _deadSkips;

    public PlanFold(ChainPlan plan)
    {
        _root = plan.Root;
        _steps = [.. plan.Stages.Select(LinkStep.Of)];
        _states = new UnitState?[_steps.Length + 1];
        _states[0] = UnitTable.Start(plan.Root);
        for (var stage = 0; stage < _steps.Length; stage++)
        {
            _states[stage + 1] = _states[stage]?.Edge(_steps[stage])?.Next;
        }

        Groups = PartitionGroup.Of(plan);
        State = Read(_states[^1], plan.Terminal);
    }

    public IReadOnlyList<PartitionGroup> Groups { get; }

    public UnitState? State { get; }

    public SkipTree DeadSkips => _deadSkips ??= SkipTree.Of(_root, _steps);

    public UnitState? StateAt(int stage) => _states[stage];

    // The state the terminal answers from: a read as a wider element hides the class the links made.
    public static UnitState? Read(UnitState? state, Terminal terminal)
    {
        var read = state is not null && terminal.Viewed ? UnitTable.Viewed(state) : state;
        return read?.Answer(terminal.Kind) is null ? null : read;
    }
}
