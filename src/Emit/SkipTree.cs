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

    public static SkipTree Of(RootKind root, IReadOnlyList<OperatorKind> operators) =>
        Of(root, UnitLinks.Of(operators));

    public static SkipTree Of(RootKind root, UnitLinks links) => new Growth(links).From(UnitTable.Start(root), 0);

    // The first tree past the bound answers for the whole chain: a filter keeps the splits before it apart.
    public static int? FirstLinkPast(RootKind root, IReadOnlyList<OperatorKind> operators, int bound) =>
        FirstLinkPast(root, UnitLinks.Of(operators), bound);

    public static int? FirstLinkPast(RootKind root, UnitLinks operators, int bound)
    {
        var runs = 0;
        for (var end = 1; end <= operators.Count; end++)
        {
            var last = end == operators.Count;
            var ended = operators[end - 1] == OperatorKind.Skip && (last || operators[end] != OperatorKind.Skip);
            runs += ended ? 1 : 0;
            if (runs > bound
                && (last || OperatorTraits.Filters(operators[end]))
                && Of(root, operators.Take(end)).FirstLinkPast(bound) is { } link)
            {
                return link;
            }
        }

        return null;
    }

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

    private sealed class Growth(UnitLinks operators)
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

        private bool Splitting(UnitState state, int link) =>
            operators[link] == OperatorKind.Skip && operators.Edge(state, link) is { SplitsAnswers: true };

        private SkipTree Grown(UnitState state, int from)
        {
            var link = from;
            while (link < operators.Count && !Splitting(state, link))
            {
                state = operators.Edge(state, link)!.Value.Next;
                link++;
            }

            if (link == operators.Count)
            {
                return Leaf(state);
            }

            var live = state;
            var end = link;
            while (end < operators.Count && operators[end] == OperatorKind.Skip)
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
