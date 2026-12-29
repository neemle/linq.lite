using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitRuntimeClassTests
{
    private const int Depth = 6;

    // Counts that keep a window, pass its end, take nothing, take everything, reach the length exactly and leave it
    // past its last index.
    private static readonly (int Skip, int Take)[] Counts = [(1, 2), (0, 0), (4, 1), (-1, int.MaxValue), (3, 3)];

    // What a skip-take stands over where a link that adds elements still has an edge behind it.
    private static readonly UnitKind[] JoinedBehindASkipTake =
    [
        UnitKind.ArrayWhere, UnitKind.ListWhere, UnitKind.ArrayWhereSelect, UnitKind.ListWhereSelect,
        UnitKind.ArrayIEnumerableWhere, UnitKind.ListIEnumerableWhere, UnitKind.ArrayIEnumerableWhereSelect,
        UnitKind.ListIEnumerableWhereSelect, UnitKind.ArraySelect, UnitKind.ListSelect,
    ];

    // What a state of Where or Select stands over where such a link has no edge behind it.
    private static readonly UnitKind[] NotJoinedBehindALambda =
    [
        UnitKind.OpaqueSequence, UnitKind.IEnumerableSkipTake, UnitKind.IteratorSelect, UnitKind.IEnumerableSelect,
        UnitKind.IEnumerableWhereSelect,
    ];

    [Fact]
    public void EveryPrefixOfEveryChainBuildsTheClassTheTableNames()
    {
        Assert.False(
            AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var optimized) && optimized,
            "size-optimised Linq is on: it builds other classes than the table names");

        var reached = new HashSet<UnitKind>();
        var exercised = new HashSet<(UnitKind, OperatorKind)>();
        var chains = Chains();
        var counted = chains.Where(chain => chain.Length > 0 && Counting(chain[0])).ToList();
        foreach (var root in CorpusRoots.All)
        {
            foreach (var counts in Counts)
            {
                chains.ForEach(chain => new Probe(root, [1, 2, 3], chain, counts).Walk(reached, exercised));
                counted.ForEach(chain => new Probe(root, [], chain, counts).Walk(reached, exercised));
            }
        }

        AssertCovered(reached, exercised);
    }

    private static bool Counting(OperatorKind op) =>
        op is OperatorKind.Skip or OperatorKind.Take or OperatorKind.TakeRange;

    private static void AssertCovered(HashSet<UnitKind> reached, HashSet<(UnitKind, OperatorKind)> exercised)
    {
        var states = TableStates.All.Select(state => state.Kind).Distinct().ToList();
        var first = Enum.GetValues<OperatorKind>().Where(LaterOperators.First).ToList();
        var pairs = states.SelectMany(kind => first.Select(op => (kind, op)));
        var missing = states.Except(reached).Select(kind => "state " + kind)
            .Concat(pairs.Except(exercised).Select(pair => "pair " + pair))
            .ToList();

        Assert.True(missing.Count == 0, "not covered: " + string.Join(", ", missing));
    }

    private static List<OperatorKind[]> Chains()
    {
        List<OperatorKind[]> chains = [];
        List<OperatorKind[]> open = [[]];
        for (var length = 0; length < Depth; length++)
        {
            var extended = open.SelectMany(Extended).ToList();
            open = [.. extended.Where(Held)];
            chains.AddRange(length == Depth - 1 ? extended : extended.Where(chain => !Held(chain)));
        }

        return chains;
    }

    private static bool Held(OperatorKind[] chain) => CorpusRoots.All.Any(root => Holds(root, chain));

    private static bool Holds(RootKind root, OperatorKind[] chain) =>
        chain.Aggregate<OperatorKind, UnitState?>(UnitTable.Start(root), (state, op) => state?.Next(op)) is not null;

    private static IEnumerable<OperatorKind[]> Extended(OperatorKind[] chain) =>
        Enum.GetValues<OperatorKind>().Where(LaterOperators.First)
            .Select<OperatorKind, OperatorKind[]>(op => [.. chain, op]);

    private sealed class Probe(RootKind root, int[] values, OperatorKind[] chain, (int Skip, int Take) counts)
    {
        public void Walk(HashSet<UnitKind> reached, HashSet<(UnitKind, OperatorKind)> exercised)
        {
            var built = Source();
            var state = UnitTable.Start(root);
            var collapsible = false;
            Assert.True(state.ReferenceClass is null, root + " is a source and not a class of System.Linq");
            reached.Add(state.Kind);
            for (var link = 0; link < chain.Length; link++)
            {
                built = Link(built, chain[link]);
                exercised.Add((state.Kind, chain[link]));
                if (state.Edge(chain[link]) is not { } edge)
                {
                    AssertRefusable(state, chain[link], built, link);
                    return;
                }

                collapsible |= edge.MayCollapse;
                if (collapsible && built is int[] { Length: 0 })
                {
                    return;
                }

                // The link handed its source on: the chain stays in the state it came from.
                if (edge.MayKeepSource && state.ReferenceClass == Class(built))
                {
                    continue;
                }

                state = edge.Next;
                reached.Add(state.Kind);
                Assert.True(
                    Named(state, built),
                    Text(link) + "expected " + state.ReferenceClass + ", built " + Class(built));
            }
        }

        private static bool Named(UnitState state, IEnumerable<int> built) =>
            state.Kind is UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence or UnitKind.OpaqueSequence
                ? Class(built).StartsWith('<')
                : state.ReferenceClass == Class(built);

        private static string Class(IEnumerable<int> built) => built.GetType().Name.Split('`')[0];

        // A link with no edge builds a class of no state, but for those the table does not hold: a range behind a
        // link that adds elements, any link behind one that stands over an opaque sequence, and a link that adds
        // elements behind the states Joinable does not name. Any other refusal is an edge the table has lost.
        private void AssertRefusable(UnitState state, OperatorKind op, IEnumerable<int> built, int link)
        {
            var held = TableStates.All.Any(other => other.ReferenceClass == Class(built));

            Assert.True(
                !held || Outside(state, op), Text(link) + "the table refuses this link, built " + Class(built));
        }

        private static bool Outside(UnitState state, OperatorKind op) => op switch
        {
            OperatorKind.TakeRange => BehindAnAddedElement(state),
            OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat => !Joinable(state),
            _ => state.IsWrapper && state.Source is { Kind: UnitKind.OpaqueSequence },
        };

        private static bool Joinable(UnitState state) => state.Source is not { } source || state.Kind switch
        {
            UnitKind.IEnumerableSkipTake => JoinedBehindASkipTake.Contains(source.Kind),
            UnitKind.IEnumerableWhere or UnitKind.IEnumerableWhereSelect or UnitKind.IteratorSelect =>
                !NotJoinedBehindALambda.Contains(source.Kind),
            _ => source.Kind != UnitKind.OpaqueSequence,
        };

        private static bool BehindAnAddedElement(UnitState state) =>
            state.IsWrapper || (state.Source is { } source && BehindAnAddedElement(source));

        private string Text(int link) => root + " of " + values.Length + " chain " + string.Join('.', chain) + " "
            + counts + ", link " + link + ": ";

        private IEnumerable<int> Source() => root switch
        {
            RootKind.Array => values.ToArray(),
            RootKind.List => new List<int>(values),
            _ => throw new ArgumentOutOfRangeException(nameof(root), root, "the probe cannot build this root"),
        };

        private IEnumerable<int> Link(IEnumerable<int> source, OperatorKind op) => op switch
        {
            OperatorKind.Where => source.Where(x => x > 0),
            OperatorKind.Select => source.Select(x => x + 1),
            OperatorKind.Append => source.Append(1),
            OperatorKind.Prepend => source.Prepend(1),
            OperatorKind.Concat => source.Concat([1]),
            _ => Indexed(source, op),
        };

        private IEnumerable<int> Indexed(IEnumerable<int> source, OperatorKind op) => op switch
        {
            OperatorKind.WhereIndexed => source.Where((x, i) => x > 0),
            OperatorKind.SelectIndexed => source.Select((x, i) => x + 1),
            _ => Cut(source, op),
        };

        private IEnumerable<int> Cut(IEnumerable<int> source, OperatorKind op) => op switch
        {
            OperatorKind.Skip => source.Skip(counts.Skip),
            OperatorKind.Take => source.Take(counts.Take),
            OperatorKind.TakeRange => source.Take(Math.Max(counts.Skip, 0)..Math.Max(counts.Take, 0)),
            _ => throw new ArgumentOutOfRangeException(nameof(op), op, "the probe cannot build this operator"),
        };
    }
}
