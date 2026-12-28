using System.Collections.Generic;
using System.Linq;
using System.Text;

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
        var tree = growth.From(start, 0, windowed ? Window : Free, string.Empty);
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

        private readonly Dictionary<(UnitState State, int From, int Counts, string Glued), SkipTree> _grown = [];
        private readonly Dictionary<(string State, int Cut, string Glued), SkipTree> _leaves = [];
        private readonly Dictionary<(string Run, SkipTree Dead, SkipTree Live), SkipTree> _nodes = [];

        // A later Skip passes under a glued selector and not a composed one, so a leaf records where each was glued.
        private readonly bool _skipsBehindASelector = steps
            .SkipWhile(step => step.Operator != OperatorKind.Skip)
            .SkipWhile(step => !OperatorTraits.Maps(step.Operator))
            .Any(step => Partitions(step) && step.Operator != OperatorKind.Take);

        public bool Spent => _grown.Count > Budget;

        public SkipTree From(UnitState state, int from, int counts, string glued)
        {
            if (Spent)
            {
                return Leaf(state, Cut(counts), glued);
            }

            if (!_grown.TryGetValue((state, from, counts, glued), out var tree))
            {
                _grown[(state, from, counts, glued)] = tree = Grown(state, from, counts, glued);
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

        private string Glued(string glued, UnitState before, UnitState after, int link) => _skipsBehindASelector
            && after.Kind == UnitKind.IteratorSelect && before.Kind != UnitKind.IteratorSelect
                ? glued + link + ";"
                : glued;

        private SkipTree Grown(UnitState state, int from, int counts, string glued)
        {
            var link = from;
            while (link < steps.Count && !Splitting(state, steps[link]))
            {
                counts = Counted(counts, link);
                var next = state.Edge(steps[link])!.Value.Next;
                glued = Glued(glued, state, next, link);
                state = next;
                link++;
            }

            if (link == steps.Count)
            {
                return Leaf(state, Cut(counts), glued);
            }

            var live = state;
            var end = link;
            while (end < steps.Count && steps[end].Operator == OperatorKind.Skip)
            {
                live = live.Next(OperatorKind.Skip)!;
                end++;
            }

            int[] run = [.. Enumerable.Range(link, end - link)];
            return Joined(run, From(state, end, counts, glued), From(live, end, Counted(counts, link), glued));
        }

        private SkipTree Leaf(UnitState state, int cut, string glued)
        {
            var key = (Enumerated(state), cut, glued);
            if (!_leaves.TryGetValue(key, out var leaf))
            {
                _leaves[key] = leaf = new SkipTree([], null, null);
            }

            return leaf;
        }

        private string Enumerated(UnitState state)
        {
            var identity = new StringBuilder();
            var filtered = false;
            for (var at = state; at is not null; at = at.Source)
            {
                if (!filtered || _skipsBehindASelector || at.Kind != UnitKind.IteratorSelect)
                {
                    identity.Append(at.Kind).Append('(').AppendJoin(',', at.Parameters).Append(')');
                }

                filtered |= at.Kind is UnitKind.IEnumerableWhere or UnitKind.IEnumerableWhereSelect;
            }

            return identity.ToString();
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
