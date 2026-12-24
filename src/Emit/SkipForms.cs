using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The bodies a chain with many Skips needs, and the steps that find one: ends with one answer share a body.
internal static class SkipForms
{
    public static SkipEdge Of(ChainShape shape) => new Growth(shape).From(new SkipPath(shape.Start, false, false), 0);

    public static IReadOnlyList<SkipForm> Reached(SkipForm root)
    {
        var reached = new Dictionary<int, SkipForm>();
        var open = new Stack<SkipForm>([root]);
        while (open.Count > 0)
        {
            var form = open.Pop();
            if (reached.TryAdd(form.Id, form) && form.Leaf is null)
            {
                open.Push(form.Dead!.Value.Form);
                open.Push(form.Live!.Value.Form);
            }
        }

        return [.. reached.Values.OrderByDescending(form => form.Id)];
    }

    private static UnitState Settled(UnitState state) => state.Kind switch
    {
        UnitKind.IEnumerableWhere => UnitTable.WhereOver(Bottom(state.Source!)),
        UnitKind.IEnumerableWhereSelect => UnitTable.WhereSelectOver(Bottom(state.Source!)),
        UnitKind.OpaqueSequence => state.Parameters.Length > 0
            ? UnitTable.RangedOver(Bottom(state.Source!))
            : UnitTable.OpaqueOver(Bottom(state.Source!)),
        _ => state,
    };

    private static UnitState Bottom(UnitState state) => state.Source is null || Ends(state.Kind)
        ? state
        : Bottom(state.Source);

    private static bool Ends(UnitKind kind) => kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect
        or UnitKind.AppendPrepend1 or UnitKind.AppendPrependN or UnitKind.Concat2 or UnitKind.ConcatN;

    private sealed class Growth(ChainShape shape)
    {
        private readonly Dictionary<(SkipPath Path, int From), SkipEdge> _grown = [];
        private readonly Dictionary<SkipEnd, SkipForm> _leaves = [];
        private readonly Dictionary<(string Run, SkipEdge Dead, SkipEdge Live), SkipForm> _steps = [];
        private readonly SortedSet<int> _places = [];
        private int _made;

        private EquatableArray<Stage> Stages => shape.Plan.Stages;

        private TerminalKind Terminal => shape.Plan.Terminal.Kind;

        private bool Trails => Terminal is TerminalKind.Last or TerminalKind.LastOrDefault;

        public SkipEdge From(SkipPath path, int from)
        {
            if (!_grown.TryGetValue((path, from), out var edge))
            {
                _grown[(path, from)] = edge = Grown(path, from);
            }

            return edge;
        }

        private static bool Splits(UnitState state, OperatorKind op) =>
            op == OperatorKind.Skip && state.Edge(op) is { SplitsAnswers: true };

        private SkipEdge Grown(SkipPath path, int from)
        {
            var place = -1;
            var link = from;
            while (link < Stages.Length && !Splits(path.State, Stages[link].Operator))
            {
                path = Passed(path, link, ref place);
                link++;
            }

            if (link == Stages.Length)
            {
                return new SkipEdge(Leaf(path), place);
            }

            var live = path;
            var passed = -1;
            var end = link;
            while (end < Stages.Length && Stages[end].Operator == OperatorKind.Skip)
            {
                live = Passed(live, end, ref passed);
                end++;
            }

            var dead = From(path, end);
            var alive = From(live, end);
            var step = Step(
                [.. Enumerable.Range(link, end - link)], dead, Set(alive, passed));
            return Set(step, place);
        }

        // A later link set on the same way stands behind a later filter, so it wins.
        private static SkipEdge Set(SkipEdge edge, int earlier) =>
            edge.Place < 0 ? edge with { Place = earlier } : edge;

        private SkipPath Passed(SkipPath path, int link, ref int place)
        {
            var state = Settled(shape.Followed(path.State, link)!);
            if (OperatorTraits.Bars(Stages[link].Operator))
            {
                return path with { State = state, Placed = false };
            }

            if (!shape.Counted(link))
            {
                return path with { State = state };
            }

            // A range from the end stands in no window behind it; without a count it is in no window at all.
            var form = shape.Form(link);
            if (form is RangeForm.KeepsLast or RangeForm.HoldsBack)
            {
                return path with { State = state, Placed = false };
            }

            if (!path.Placed && Trails)
            {
                place = link;
                _places.Add(link);
            }

            return new SkipPath(state, true, form == RangeForm.FromStart && (path.Placed || Trails));
        }

        private SkipForm Leaf(SkipPath path)
        {
            var state = path.State;
            var emission = state.Answer(Terminal) ?? TerminalEmission.FusedAggregateSeed;
            var answer = new UnitAnswer(emission, state.Walk(Terminal));
            var trails = emission
                is TerminalEmission.IteratorSelectLast or TerminalEmission.IteratorSelectLastOrDefault;
            var window = state.Kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect;
            var end = new SkipEnd(window ? state.Kind : null, path.Cuts, state.Window is not null, answer, trails);
            if (!_leaves.TryGetValue(end, out var leaf))
            {
                var shared = shape.Sharing(state, path.Cuts, trails ? _places : null);
                _leaves[end] = leaf = new SkipForm(_made++, [], null, null, shared);
            }

            return leaf;
        }

        private SkipEdge Step(IReadOnlyList<int> run, SkipEdge dead, SkipEdge live)
        {
            if (dead == live)
            {
                return live;
            }

            var key = (string.Join(",", run), dead, live);
            if (!_steps.TryGetValue(key, out var step))
            {
                _steps[key] = step = new SkipForm(_made++, run, dead, live, null);
            }

            return new SkipEdge(step, -1);
        }
    }
}
