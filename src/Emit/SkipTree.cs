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

    public IReadOnlyList<int> Run { get; }

    public SkipTree? Dead { get; }

    public SkipTree? Live { get; }

    public bool Splits => Run.Count > 0;

    public int Leaves => Splits ? Dead!.Leaves + Live!.Leaves : 1;

    public static SkipTree Of(RootKind root, IReadOnlyList<OperatorKind> operators) =>
        Of(root, [.. operators.Select(op => new LinkStep(op))]);

    public static SkipTree Of(RootKind root, IReadOnlyList<LinkStep> steps) => Of(root, steps, false);

    private static SkipTree Of(RootKind root, IReadOnlyList<LinkStep> steps, bool open) =>
        new Growth(steps, open).From(UnitTable.Start(root), 0, root == RootKind.Collection ? Free : Window);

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
                && Of(root, [.. steps.Take(end)], !last).FirstLinkPast(bound) is { } link)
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

    private sealed class Growth(IReadOnlyList<LinkStep> steps, bool open)
    {
        private readonly Dictionary<(UnitState State, int From, int Counts), SkipTree> _grown = [];
        private readonly Dictionary<(string State, int Cut), SkipTree> _leaves = [];
        private readonly Dictionary<(string Run, SkipTree Dead, SkipTree Live), SkipTree> _nodes = [];

        public SkipTree From(UnitState state, int from, int counts)
        {
            if (!_grown.TryGetValue((state, from, counts), out var tree))
            {
                _grown[(state, from, counts)] = tree = Grown(state, from, counts);
            }

            return tree;
        }

        private static bool Separates(LinkStep step) =>
            OperatorTraits.Filters(step.Operator) || OperatorTraits.Indexed(step.Operator)
            || (step.Operator == OperatorKind.TakeRange && step.FromEnd);

        private static bool Partitions(LinkStep step) =>
            step.Operator is OperatorKind.Skip or OperatorKind.Take or OperatorKind.TakeRange;

        private int Counted(int counts, int link) => Separates(steps[link]) ? Free
            : counts == Free && Partitions(steps[link]) ? link
            : counts;

        private int Cut(int counts) => open || counts < 0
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

            var run = Enumerable.Range(link, end - link).ToList();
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
