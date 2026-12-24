using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The bodies a chain with many Skips needs, and the steps that find one: ends with one answer share a body.
internal static class SkipForms
{
    public static SkipForm Of(ChainShape shape) => new Growth(shape).From(new SkipPath(shape.Start, false, -1), 0);

    public static IReadOnlyList<SkipForm> Reached(SkipForm root)
    {
        var reached = new Dictionary<int, SkipForm>();
        var open = new Stack<SkipForm>([root]);
        while (open.Count > 0)
        {
            var form = open.Pop();
            if (reached.TryAdd(form.Id, form) && form.Leaf is null)
            {
                open.Push(form.Dead!);
                open.Push(form.Live!);
            }
        }

        return [.. reached.Values.OrderByDescending(form => form.Id)];
    }

    private static UnitState Settled(UnitState state) => state.Kind switch
    {
        UnitKind.IEnumerableWhere => UnitTable.WhereOver(Bottom(state.Source!)),
        UnitKind.IEnumerableWhereSelect => UnitTable.WhereSelectOver(Bottom(state.Source!)),
        UnitKind.OpaqueSequence => UnitTable.OpaqueOver(Bottom(state.Source!)),
        _ => state,
    };

    private static UnitState Bottom(UnitState state) => state.Source is null || Ends(state.Kind)
        ? state
        : Bottom(state.Source);

    private static bool Ends(UnitKind kind) => kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect
        or UnitKind.AppendPrepend1 or UnitKind.Concat2;

    private sealed class Growth(ChainShape shape)
    {
        private readonly Dictionary<(SkipPath Path, int From), SkipForm> _grown = [];
        private readonly Dictionary<SkipEnd, SkipForm> _leaves = [];
        private readonly Dictionary<(string Run, int Dead, int Live), SkipForm> _steps = [];
        private int _made;

        private EquatableArray<Stage> Stages => shape.Plan.Stages;

        private TerminalKind Terminal => shape.Plan.Terminal.Kind;

        private bool Trails => Terminal is TerminalKind.Last or TerminalKind.LastOrDefault;

        public SkipForm From(SkipPath path, int from)
        {
            if (!_grown.TryGetValue((path, from), out var form))
            {
                _grown[(path, from)] = form = Grown(path, from);
            }

            return form;
        }

        private static bool Splits(UnitState state, OperatorKind op) =>
            op == OperatorKind.Skip && state.Edge(op) is { SplitsAnswers: true };

        private SkipForm Grown(SkipPath path, int from)
        {
            var link = from;
            while (link < Stages.Length && !Splits(path.State, Stages[link].Operator))
            {
                path = Passed(path, link);
                link++;
            }

            if (link == Stages.Length)
            {
                return Leaf(path);
            }

            var live = path;
            var end = link;
            while (end < Stages.Length && Stages[end].Operator == OperatorKind.Skip)
            {
                live = Passed(live, end);
                end++;
            }

            return Step([.. Enumerable.Range(link, end - link)], From(path, end), From(live, end));
        }

        private SkipPath Passed(SkipPath path, int link)
        {
            var op = Stages[link].Operator;
            var state = Settled(path.State.Next(op)!);
            if (OperatorTraits.Filters(op))
            {
                return path with { State = state, Place = -1 };
            }

            return shape.Counted(link)
                ? new SkipPath(state, true, path.Place < 0 && Trails ? link : path.Place)
                : path with { State = state };
        }

        private SkipForm Leaf(SkipPath path)
        {
            var state = path.State;
            var emission = state.Answer(Terminal) ?? TerminalEmission.FusedAggregateSeed;
            var answer = new UnitAnswer(emission, state.Walk(Terminal));
            var trailing = emission
                is TerminalEmission.IteratorSelectLast or TerminalEmission.IteratorSelectLastOrDefault;
            var window = state.Kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect;
            var place = trailing ? path.Place : -1;
            var end = new SkipEnd(window ? state.Kind : null, path.Cuts, state.Window is not null, answer, place);
            if (!_leaves.TryGetValue(end, out var leaf))
            {
                var shared = shape.Sharing(state, path.Cuts, place);
                _leaves[end] = leaf = new SkipForm(_made++, [], null, null, shared);
            }

            return leaf;
        }

        private SkipForm Step(IReadOnlyList<int> run, SkipForm dead, SkipForm live)
        {
            if (dead.Id == live.Id)
            {
                return live;
            }

            var key = (string.Join(",", run), dead.Id, live.Id);
            if (!_steps.TryGetValue(key, out var step))
            {
                _steps[key] = step = new SkipForm(_made++, run, dead, live, null);
            }

            return step;
        }
    }
}
