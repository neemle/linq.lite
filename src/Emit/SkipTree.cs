using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed class SkipTree
{
    private const int Margin = 2;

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

    public IEnumerable<IReadOnlyList<int>> Runs() => Splits ? [Run, .. Dead!.Runs(), .. Live!.Runs()] : [];

    public IEnumerable<IReadOnlyList<int>> Leaves(IReadOnlyList<int> dropped) => Splits
        ? [.. Dead!.Leaves([.. dropped, .. Run]), .. Live!.Leaves(dropped)]
        : [dropped];

    public static SkipTree Of(RootKind root, IReadOnlyList<OperatorKind> operators) =>
        Of(UnitTable.Start(root), operators);

    public static SkipTree Of(UnitState start, IReadOnlyList<OperatorKind> operators) =>
        new Growth(operators).From(start, 0);

    // Every dead Skip below a Where doubles the tree, so a chain far past the bound is judged by its beginning.
    public static int? FirstLinkPast(RootKind root, IReadOnlyList<OperatorKind> operators, int bound)
    {
        var far = Enumerable.Range(1, operators.Count)
            .Where(length => operators[length - 1] == OperatorKind.Skip)
            .Skip(bound + Margin)
            .Select(length => Of(root, [.. operators.Take(length)]))
            .FirstOrDefault(tree => tree.FirstLinkPast(bound + Margin) is not null);
        return (far ?? Of(root, operators)).FirstLinkPast(bound);
    }

    private int? FirstLinkPast(int bound)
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

    private sealed class Growth(IReadOnlyList<OperatorKind> operators)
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

        private static bool Splitting(UnitState state, OperatorKind op) =>
            op == OperatorKind.Skip && state.Edge(op) is { SplitsAnswers: true };

        private SkipTree Grown(UnitState state, int from)
        {
            var link = from;
            while (link < operators.Count && !Splitting(state, operators[link]))
            {
                state = state.Next(operators[link])!;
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
