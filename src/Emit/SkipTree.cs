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

    public IReadOnlyList<int> Run { get; }

    public SkipTree? Dead { get; }

    public SkipTree? Live { get; }

    public bool Splits => Run.Count > 0;

    public int Leaves => Splits ? Dead!.Leaves + Live!.Leaves : 1;

    public static SkipTree Of(RootKind root, IReadOnlyList<OperatorKind> operators) =>
        Of(root, [.. operators.Select(op => new LinkStep(op))]);

    public static SkipTree Of(RootKind root, IReadOnlyList<LinkStep> steps) =>
        new Growth(steps).From(UnitTable.Start(root), 0);

    public static int? FirstLinkPast(RootKind root, IReadOnlyList<OperatorKind> operators, int bound) =>
        FirstLinkPast(root, [.. operators.Select(op => new LinkStep(op))], bound);

    // The first tree past the bound answers for the whole chain: a filter keeps the splits before it apart.
    public static int? FirstLinkPast(RootKind root, IReadOnlyList<LinkStep> steps, int bound)
    {
        var runs = 0;
        for (var end = 1; end <= steps.Count; end++)
        {
            var last = end == steps.Count;
            var ended = Skips(steps[end - 1]) && (last || !Skips(steps[end]));
            runs += ended ? 1 : 0;
            if (runs > bound
                && (last || OperatorTraits.Filters(steps[end].Operator))
                && Of(root, [.. steps.Take(end)]).FirstLinkPast(bound) is { } link)
            {
                return link;
            }
        }

        return null;
    }

    private static bool Skips(LinkStep step) => step.Operator == OperatorKind.Skip;

    public int? FirstLinkPast(int bound)
    {
        IEnumerable<SkipTree> level = [this];
        for (var depth = 0; depth < bound; depth++)
        {
            level = level.Where(node => node.Splits)
                .SelectMany(node => new[] { node.Dead!, node.Live! })
                .Distinct()
                .ToList();
        }

        return level.Where(node => node.Splits).Select(node => (int?)node.Run[0]).Min();
    }

    private sealed class Growth(IReadOnlyList<LinkStep> steps)
    {
        private readonly Dictionary<(UnitState State, int From), SkipTree> _grown = [];
        private readonly Dictionary<UnitState, SkipTree> _leaves = [];
        private readonly Dictionary<(string Run, SkipTree Dead, SkipTree Live), SkipTree> _nodes = [];

        public SkipTree From(UnitState state, int from)
        {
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

            return Joined([.. Enumerable.Range(link, end - link)], From(state, end), From(live, end));
        }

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
