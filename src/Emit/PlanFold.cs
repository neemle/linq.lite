using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// What the operators of a plan fold to, computed once and shared by every carrier of its layout.
internal sealed class PlanFold
{
    private readonly LinkStep[] _steps;
    private readonly UnitState?[] _states;
    private readonly Lazy<SkipTree?> _deadSkips;
    private readonly Lazy<bool> _uniform;

    public PlanFold(ChainPlan plan, bool pulls = false)
    {
        _steps = [.. plan.Stages.Select(LinkStep.Of)];
        _states = new UnitState?[_steps.Length + 1];
        var start = pulls ? UnitTable.Of(UnitKind.ListOpaqueSequence) : UnitTable.Start(plan.Root);
        _states[0] = start;
        for (var stage = 0; stage < _steps.Length; stage++)
        {
            _states[stage + 1] = _states[stage]?.Edge(_steps[stage])?.Next;
        }

        Groups = PartitionGroup.Of(plan);
        State = Read(_states[^1], plan.Terminal);
        _deadSkips = new Lazy<SkipTree?>(() => SkipTree.Of(start, _steps));
        _uniform = new Lazy<bool>(() => plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Range)
            && UnitTable.OverBound(plan.Root, [.. plan.Stages.Select(stage => stage.Operator)]));
    }

    public IReadOnlyList<PartitionGroup> Groups { get; }

    public UnitState? State { get; }

    public SkipTree? DeadSkips => _deadSkips.Value;

    public bool Uniform => _uniform.Value;

    public bool HoldsASequence => _states.Skip(1).Any(state => state?.Kind == UnitKind.OpaqueSequence);

    public UnitState? StateAt(int stage) => _states[stage];

    public static UnitState? Read(UnitState? state, Terminal terminal)
    {
        var read = state is not null && terminal.Viewed ? UnitTable.Viewed(state) : state;
        // A bare array or list is its own state: what it answers is written without a cell of the table.
        return read?.Kind is UnitKind.ArrayRoot or UnitKind.ListRoot || read?.Answer(terminal.Kind) is not null
            ? read
            : null;
    }
}
