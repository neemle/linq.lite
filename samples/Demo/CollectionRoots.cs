// A concrete collection as the root of a chain: the answers over it, behind a link and for a terminal alone.
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Collections.ObjectModel;

static class CollectionRoots
{
    public static Scenario[] All(int[] data)
    {
        var pairs = new Dictionary<int, int>();
        foreach (var item in data) pairs[item] = item * 2;
        return
        [
            .. Hashed(new HashSet<int>(data), [], Emptied(data), new Bag(data)),
            .. Queued(new Queue<int>(data), []),
            .. Stacked(new Stack<int>(data), []),
            .. Views(pairs, []),
            .. Text("abcdefghij", ""),
            .. Frozen(ImmutableArray.Create(data), []),
            .. Segments(new ArraySegment<int>(data, 1, 7), new ArraySegment<int>(data, 0, 0)),
            .. Derived(new Marked(data)),
            .. Trees(new SortedSet<int>(data), new LinkedList<int>(data), ImmutableList.Create(data)),
            .. Wrapped(ImmutableHashSet.Create(data), new Collection<int>([.. data]), [.. data], new Shelf(data)),
            .. Concurrent(new ConcurrentDictionary<int, int>(pairs)),
            .. Stepped(new SortedDictionary<int, int>(pairs)),
            .. Asked([.. data], [.. data], [7], new HashSet<int>(data), pairs),
            .. Counted(data, new ArraySegment<int>(data), new Marked(data)),
        ];
    }

    private static HashSet<int> Emptied(int[] data)
    {
        var set = new HashSet<int>(data);
        set.RemoveWhere(x => x > 0);
        return set;
    }

    private static Scenario[] Hashed(HashSet<int> set, HashSet<int> none, HashSet<int> emptied, Bag bag) =>
    [
        new("hash-set-where-count", Gate.Zero, () => set.Where(x => x > 2).Count()),
        new("hash-set-where-select-sum", Gate.Zero, () => set.Where(x => x > 2).Select(x => x * 2).Sum()),
        new("hash-set-countp", Gate.Zero, () => set.Count(x => x > 2)),
        new("hash-set-anyp", Gate.Zero, () => set.Any(x => x > 8) ? 1 : 0),
        new("hash-set-sum", Gate.Zero, () => set.Sum()),
        new("hash-set-min", Gate.Zero, () => set.Min()),
        new("hash-set-max", Gate.Zero, () => set.Max()),
        new("hash-set-first", Gate.Zero, () => set.First()),
        new("hash-set-last", Gate.Zero, () => set.Last()),
        new("hash-set-elementat", Gate.Zero, () => set.ElementAt(3)),
        new("hash-set-where-tolist", Gate.NoMore, Items: () => set.Where(x => x > 2).ToList(), Capacity: false),
        new("hash-set-select-toarray", Gate.NoMore, Elements: () => set.Select(x => x + 1).ToArray()),
        new("empty-hash-set-where-count", Gate.Zero, () => none.Where(x => x > 0).Count()),
        new("emptied-hash-set-where-sum", Gate.Zero, () => emptied.Where(x => x > 0).Sum()),
        new("subclass-hash-set-where-count", Gate.NoMore, () => bag.Where(x => x > 2).Count()),
        new("subclass-hash-set-sum", Gate.NoMore, () => bag.Sum()),
    ];

    private static Scenario[] Queued(Queue<int> queue, Queue<int> none) =>
    [
        new("queue-where-count", Gate.Zero, () => queue.Where(x => x > 2).Count()),
        new("queue-where-select-sum", Gate.Zero, () => queue.Where(x => x > 2).Select(x => x * 2).Sum()),
        new("queue-countp", Gate.Zero, () => queue.Count(x => x > 2)),
        new("queue-sum", Gate.Zero, () => queue.Sum()),
        new("queue-first", Gate.Zero, () => queue.First()),
        new("queue-where-tolist", Gate.NoMore, Items: () => queue.Where(x => x > 2).ToList(), Capacity: false),
        new("empty-queue-where-count", Gate.Zero, () => none.Where(x => x > 0).Count()),
    ];

    private static Scenario[] Stacked(Stack<int> stack, Stack<int> none) =>
    [
        new("stack-where-count", Gate.Zero, () => stack.Where(x => x > 2).Count()),
        new("stack-where-select-sum", Gate.Zero, () => stack.Where(x => x > 2).Select(x => x * 2).Sum()),
        new("stack-countp", Gate.Zero, () => stack.Count(x => x > 2)),
        new("stack-sum", Gate.Zero, () => stack.Sum()),
        new("stack-first", Gate.Zero, () => stack.First()),
        new("stack-where-tolist", Gate.NoMore, Items: () => stack.Where(x => x > 2).ToList(), Capacity: false),
        new("empty-stack-where-count", Gate.Zero, () => none.Where(x => x > 0).Count()),
    ];

    private static Scenario[] Views(Dictionary<int, int> pairs, Dictionary<int, int> none) =>
    [
        new("keys-where-count", Gate.Zero, () => pairs.Keys.Where(x => x > 2).Count()),
        new("keys-sum", Gate.Zero, () => pairs.Keys.Sum()),
        new("keys-longcount", Gate.Zero, () => pairs.Keys.LongCount()),
        new("values-where-select-sum", Gate.Zero, () => pairs.Values.Where(x => x > 4).Select(x => x + 1).Sum()),
        new("values-countp", Gate.Zero, () => pairs.Values.Count(x => x > 4)),
        new("values-where-tolist", Gate.NoMore, Items: () => pairs.Values.Where(x => x > 4).ToList(), Capacity: false),
        new("empty-keys-where-count", Gate.Zero, () => none.Keys.Where(x => x > 0).Count()),
        new("dictionary-where-count", Gate.Zero, () => pairs.Where(p => p.Key > 2).Count()),
        new("dictionary-select-sum", Gate.Zero, () => pairs.Select(p => p.Value).Sum()),
        new("dictionary-countp", Gate.Zero, () => pairs.Count(p => p.Value > 4)),
    ];

    private static Scenario[] Text(string text, string none) =>
    [
        new("string-where-count", Gate.Zero, () => text.Where(c => c > 'c').Count()),
        new("string-select-sum", Gate.Zero, () => text.Select(c => (int)c).Sum()),
        new("string-countp", Gate.Zero, () => text.Count(c => c > 'c')),
        new("string-count", Gate.Zero, () => text.Count()),
        new("string-any", Gate.Zero, () => text.Any() ? 1 : 0),
        new("string-contains", Gate.Zero, () => Enumerable.Contains(text, 'h') ? 1 : 0),
        new("string-elementat", Gate.Zero, () => text.ElementAt(4)),
        new("string-first", Gate.Zero, () => text.First()),
        new("string-last", Gate.Zero, () => text.Last()),
        new("string-min", Gate.Zero, () => text.Min()),
        new("string-max", Gate.Zero, () => text.Max()),
        new("string-toarray", Gate.NoMore, Elements: () => text.ToArray()),
        new("string-where-tolist", Gate.NoMore, () => text.Where(c => c > 'c').ToList().Count),
        new("empty-string-where-count", Gate.Zero, () => none.Where(c => c > 'c').Count()),
    ];

    // Where, Select, Any and First bind to ImmutableArrayExtensions; the rest reach Enumerable with a box.
    private static Scenario[] Frozen(ImmutableArray<int> frozen, ImmutableArray<int> none) =>
    [
        new("immutable-array-where-count", Gate.Zero, () => frozen.Where(x => x > 2).Count()),
        new("immutable-array-select-sum", Gate.Zero, () => frozen.Select(x => x * 2).Sum()),
        new("immutable-array-where-any", Gate.Zero, () => frozen.Where(x => x > 8).Any() ? 1 : 0),
        new("immutable-array-where-first", Gate.Zero, () => frozen.Where(x => x > 4).First()),
        new("immutable-array-countp", Gate.NoMore, () => frozen.Count(x => x > 2)),
        new("immutable-array-sum", Gate.NoMore, () => frozen.Sum()),
        new("immutable-array-min", Gate.NoMore, () => frozen.Min()),
        new("immutable-array-max", Gate.NoMore, () => frozen.Max()),
        new("immutable-array-longcount", Gate.NoMore, () => frozen.LongCount()),
        new("empty-immutable-array-where-count", Gate.Zero, () => none.Where(x => x > 0).Count()),
    ];

    private static Scenario[] Segments(ArraySegment<int> segment, ArraySegment<int> none) =>
    [
        new("segment-where-count", Gate.NoMore, () => segment.Where(x => x > 2).Count()),
        new("segment-where-select-sum", Gate.NoMore, () => segment.Where(x => x > 2).Select(x => x * 2).Sum()),
        new("segment-countp", Gate.NoMore, () => segment.Count(x => x > 2)),
        new("segment-sum", Gate.NoMore, () => segment.Sum()),
        new("segment-first", Gate.NoMore, () => segment.First()),
        new("segment-where-tolist", Gate.NoMore, Items: () => segment.Where(x => x > 2).ToList(), Capacity: false),
        new("segment-select-toarray", Gate.NoMore, Elements: () => segment.Select(x => x + 1).ToArray()),
        new("empty-segment-where-count", Gate.NoMore,() => none.Where(x => x > 0).Count()),
    ];

    private static Scenario[] Derived(Marked marked) =>
    [
        new("subclass-list-where-count", Gate.NoMore, () => marked.Where(x => x > 2).Count()),
        new("subclass-list-where-select-sum", Gate.NoMore, () => marked.Where(x => x > 2).Select(x => x * 2).Sum()),
        new("subclass-list-where-first", Gate.NoMore, () => marked.Where(x => x > 4).First()),
        new("subclass-list-select-tolist", Gate.NoMore, Items: () => marked
            .Select(x => x + 1).ToList(), Capacity: false),
        new("subclass-list-countp", Gate.NoMore, () => marked.Count(x => x > 2)),
        new("subclass-list-sum", Gate.NoMore, () => marked.Sum()),
    ];

    private static Scenario[] Trees(SortedSet<int> sorted, LinkedList<int> linked, ImmutableList<int> immutable) =>
    [
        new("sorted-set-where-count", Gate.NoMore, () => sorted.Where(x => x > 2).Count()),
        new("sorted-set-sum", Gate.NoMore, () => sorted.Sum()),
        new("linked-list-where-count", Gate.Zero, () => linked.Where(x => x > 2).Count()),
        new("linked-list-sum", Gate.Zero, () => linked.Sum()),
        new("immutable-list-where-count", Gate.NoMore, () => immutable.Where(x => x > 2).Count()),
        new("immutable-list-sum", Gate.NoMore, () => immutable.Sum()),
    ];

    private static Scenario[] Wrapped(
        ImmutableHashSet<int> hashed, Collection<int> collection, ReadOnlyCollection<int> frozen, Shelf shelf) =>
    [
        new("immutable-hash-set-where-count", Gate.NoMore, () => hashed.Where(x => x > 2).Count()),
        new("immutable-hash-set-sum", Gate.NoMore, () => hashed.Sum()),
        new("collection-where-count", Gate.NoMore, () => collection.Where(x => x > 2).Count()),
        new("collection-sum", Gate.NoMore, () => collection.Sum()),
        new("read-only-collection-where-count", Gate.NoMore, () => frozen.Where(x => x > 2).Count()),
        new("read-only-collection-sum", Gate.NoMore, () => frozen.Sum()),
        new("user-collection-where-count", Gate.NoMore, () => shelf.Where(x => x > 2).Count()),
        new("user-collection-sum", Gate.NoMore, () => shelf.Sum()),
    ];

    private static Scenario[] Concurrent(ConcurrentDictionary<int, int> pairs) =>
    [
        new("concurrent-dictionary-where-count", Gate.NoMore, () => pairs.Where(p => p.Key > 2).Count()),
        new("concurrent-dictionary-select-sum", Gate.NoMore, () => pairs.Select(p => p.Value).Sum()),
    ];

    // A framework collection walked through IEnumerator<T>: the elements a chain only steps over are not read.
    private static Scenario[] Stepped(SortedDictionary<int, int> pairs) =>
    [
        new("sorted-dictionary-skip-first", Gate.NoMore, () => pairs.Skip(4).First().Key),
        new("sorted-values-skip-first", Gate.NoMore, () => pairs.Values.Skip(4).First()),
        new("sorted-values-elementat", Gate.NoMore, () => pairs.Values.ElementAt(4)),
        new("sorted-values-skip-sum", Gate.NoMore, () => pairs.Values.Skip(4).Sum()),
    ];

    // A terminal alone, on a root whose static type settles a test System.Linq makes at run time.
    private static Scenario[] Asked(
        ICollection<int> held, IList<int> indexed, IList<int> one, HashSet<int> set, Dictionary<int, int> pairs) =>
    [
        new("collection-interface-count", Gate.Zero, () => held.Count()),
        new("collection-interface-any", Gate.Zero, () => held.Any() ? 1 : 0),
        new("collection-interface-contains", Gate.Zero, () => Enumerable.Contains(held, 9) ? 1 : 0),
        new("list-interface-count", Gate.Zero, () => indexed.Count()),
        new("list-interface-any", Gate.Zero, () => indexed.Any() ? 1 : 0),
        new("list-interface-elementat", Gate.Zero, () => indexed.ElementAt(4)),
        new("list-interface-single", Gate.Zero, () => one.Single()),
        new("hash-set-count", Gate.Zero, () => set.Count()),
        new("hash-set-any", Gate.Zero, () => set.Any() ? 1 : 0),
        new("hash-set-tolist", Gate.NoMore, Items: () => set.ToList()),
        new("hash-set-toarray", Gate.NoMore, Elements: () => set.ToArray()),
        new("keys-count", Gate.Zero, () => pairs.Keys.Count()),
        new("keys-any", Gate.Zero, () => pairs.Keys.Any() ? 1 : 0),
        new("keys-tolist", Gate.NoMore, Items: () => pairs.Keys.ToList()),
        new("values-contains", Gate.Zero, () => pairs.Values.Contains(10) ? 1 : 0),
        new("values-toarray", Gate.NoMore, Elements: () => pairs.Values.ToArray()),
    ];

    // A queue and a stack held where nothing else is ever stored: their run-time type is known.
    private static Scenario[] Counted(int[] data, ArraySegment<int> segment, Marked marked)
    {
        var queue = new Queue<int>(data);
        var stack = new Stack<int>(data);
        return
        [
            new("queue-count", Gate.Zero, () => queue.Count()),
            new("queue-longcount", Gate.Zero, () => queue.LongCount()),
            new("queue-tolist", Gate.NoMore, Items: () => queue.ToList()),
            new("stack-count", Gate.Zero, () => stack.Count()),
            new("stack-tolist", Gate.NoMore, Items: () => stack.ToList()),
            new("segment-count", Gate.NoMore, () => segment.Count()),
            new("subclass-list-count", Gate.Zero, () => marked.Count()),
            new("subclass-list-any", Gate.Zero, () => marked.Any() ? 1 : 0),
        ];
    }

    private sealed class Bag(int[] items) : HashSet<int>(items);

    private sealed class Shelf(int[] items) : IEnumerable<int>
    {
        public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)items).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
