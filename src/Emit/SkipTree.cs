using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed class SkipTree
{
    private const int Window = -2;
    private const int Free = -1;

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
        var windowed = start.Kind is UnitKind.ArrayRoot or UnitKind.ListRoot or UnitKind.IndexedRoot;
        var growth = new Growth(steps);
        var tree = growth.From(start, 0, windowed ? Window : Free);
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

        private readonly Dictionary<(UnitState State, int From, int Counts), SkipTree> _grown = [];
        private readonly Dictionary<(string State, int Cut), SkipTree> _leaves = [];
        private readonly Dictionary<(string Run, SkipTree Dead, SkipTree Live), SkipTree> _nodes = [];

        public bool Spent => _grown.Count > Budget;

        public SkipTree From(UnitState state, int from, int counts)
        {
            if (Spent)
            {
                return Leaf(state, Cut(counts));
            }

            if (!_grown.TryGetValue((state, from, counts), out var tree))
            {
                _grown[(state, from, counts)] = tree = Grown(state, from, counts);
            }

            return tree;
        }

        private static bool Separates(LinkStep step) =>
            OperatorTraits.Bars(step.Operator) || (step.Operator == OperatorKind.TakeRange && step.FromEnd);

        private static bool Partitions(LinkStep step) =>
            step.Operator is OperatorKind.Skip or OperatorKind.Take or OperatorKind.TakeRange;

        private int Counted(int counts, int link) => Separates(steps[link]) ? Free
            : counts == Free && Partitions(steps[link]) ? link
            : counts;

        private int Cut(int counts) => counts < 0
            ? Free
            : Enumerable.Range(counts, steps.Count - counts)
                .Where(link => OperatorTraits.Maps(steps[link].Operator))
                .DefaultIfEmpty(steps.Count)
                .First();

        private static bool Splitting(UnitState state, LinkStep step) =>
            step.Operator == OperatorKind.Skip && state.Edge(step) is { SplitsAnswers: true };

        private SkipTree Grown(UnitState state, int from, int counts)
        {
            var link = from;
            while (link < steps.Count && !Splitting(state, steps[link]))
            {
                counts = Counted(counts, link);
                state = state.Edge(steps[link])!.Value.Next;
                link++;
            }

            if (link == steps.Count)
            {
                return Leaf(state, Cut(counts));
            }

            var live = state;
            var end = link;
            while (end < steps.Count && steps[end].Operator == OperatorKind.Skip)
            {
                live = live.Next(OperatorKind.Skip)!;
                end++;
            }

            int[] run = [.. Enumerable.Range(link, end - link)];
            return Joined(run, From(state, end, counts), From(live, end, Counted(counts, link)));
        }

        private SkipTree Leaf(UnitState state, int cut)
        {
            var key = (Enumerated(state, false), cut);
            if (!_leaves.TryGetValue(key, out var leaf))
            {
                _leaves[key] = leaf = new SkipTree([], null, null);
            }

            return leaf;
        }

        private static string Enumerated(UnitState state, bool filtered)
        {
            var under = filtered || state.Kind is UnitKind.IEnumerableWhere or UnitKind.IEnumerableWhereSelect;
            var head = filtered && state.Kind == UnitKind.IteratorSelect
                ? string.Empty
                : state.Kind + "(" + string.Join(",", state.Parameters) + ")";
            return state.Source is { } source ? head + Enumerated(source, under) : head;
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
