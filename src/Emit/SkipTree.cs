using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed class SkipTree
{
    private SkipTree(IReadOnlyList<int> run, SkipTree? dead, SkipTree? live)
    {
        Run = run;
        Dead = dead;
        Live = live;
    }

    public static SkipTree None { get; } = new([], null, null);

    public IReadOnlyList<int> Run { get; }

    public SkipTree? Dead { get; }

    public SkipTree? Live { get; }

    public bool Splits => Run.Count > 0;

    public IEnumerable<IReadOnlyList<int>> Runs() => Splits ? [Run, .. Dead!.Runs(), .. Live!.Runs()] : [];

    public int Leaves => Splits ? Dead!.Leaves + Live!.Leaves : 1;


    public static SkipTree? Of(RootKind root, IReadOnlyList<OperatorKind> operators) =>
        Of(UnitTable.Start(root), [.. operators.Select(op => new LinkStep(op))]);

    public static SkipTree? Of(UnitState start, IReadOnlyList<LinkStep> steps)
    {
        var growth = new Growth(steps);
        var tree = growth.From(start, 0);
        return growth.Spent || tree.Deeper(UnitTable.DeadSkipBound) ? null : tree;
    }

    private bool Deeper(int bound)
    {
        IEnumerable<SkipTree> level = [this];
        for (var depth = 0; depth < bound; depth++)
        {
            level = level.Where(node => node.Splits)
                .SelectMany(node => new[] { node.Dead!, node.Live! })
                .Distinct()
                .ToList();
        }

        return level.Any(node => node.Splits);
    }

    private sealed class Growth(IReadOnlyList<LinkStep> steps)
    {
        private const int Budget = 256;

        private readonly Dictionary<(UnitState State, int From), SkipTree> _grown = [];
        private readonly Dictionary<UnitState, SkipTree> _leaves = [];
        private readonly Dictionary<(string Run, SkipTree Dead, SkipTree Live), SkipTree> _nodes = [];

        public bool Spent => _grown.Count > Budget;

        public SkipTree From(UnitState state, int from)
        {
            if (Spent)
            {
                return Leaf(state);
            }

            if (!_grown.TryGetValue((state, from), out var tree))
            {
                _grown[(state, from)] = tree = Grown(state, from);
            }

            return tree;
        }

        private static bool Splitting(UnitState state, LinkStep step) =>
            step.Operator == OperatorKind.Skip && state.Edge(step) is { SplitsAnswers: true };

        private SkipTree Grown(UnitState state, int from)
        {
            var link = from;
            while (link < steps.Count && !Splitting(state, steps[link]))
            {
                state = state.Edge(steps[link])!.Value.Next;
                link++;
            }

            if (link == steps.Count)
            {
                return Leaf(state);
            }

            var live = state;
            var end = link;
            while (end < steps.Count && steps[end].Operator == OperatorKind.Skip)
            {
                live = live.Next(OperatorKind.Skip)!;
                end++;
            }

            int[] run = [.. Enumerable.Range(link, end - link)];
            var (dead, passed) = (From(state, end), From(live, end));
            return state.Kind == UnitKind.ListSelect || !Moves(end, dead)
                ? Joined(run, dead, passed)
                : Node(run, dead, passed);
        }

        private bool Moves(int from, SkipTree dead) =>
            dead.Splits
            && !steps.Skip(from).Take(dead.Run[0] - from).Any(step => OperatorTraits.Filters(step.Operator));

        private SkipTree Leaf(UnitState state)
        {
            if (!_leaves.TryGetValue(state, out var leaf))
            {
                _leaves[state] = leaf = new SkipTree([], null, null);
            }

            return leaf;
        }

        private SkipTree Joined(IReadOnlyList<int> run, SkipTree dead, SkipTree live)
        {
            if (dead == live)
            {
                return live;
            }

            return dead.Splits && dead.Live == live
                ? Node([.. run, .. dead.Run], dead.Dead!, live)
                : Node(run, dead, live);
        }

        private SkipTree Node(IReadOnlyList<int> run, SkipTree dead, SkipTree live)
        {
            var key = (string.Join(",", run), dead, live);
            if (!_nodes.TryGetValue(key, out var node))
            {
                _nodes[key] = node = new SkipTree(run, dead, live);
            }

            return node;
        }
    }
}
