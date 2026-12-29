// Calls that end in a caught exception, over collection roots and over element types no generated file can write.
using System.Collections.Immutable;
using System.Collections.ObjectModel;

static class ThrowingChains
{
    public static Scenario[] All(int[] data) =>
    [
        .. Hashed(new HashSet<int>(data), []),
        .. Queued(new Queue<int>(data), []),
        .. Stacked(new Stack<int>(data), []),
        .. Derived(new Marked(data), new Marked([])),
        .. Walked(new Open(data)),
        .. Carried(data),
        .. Paired(new Dictionary<int, int> { [3] = 3, [1] = 1, [5] = 5 }, []),
        .. Texted("abcdefghij", ""),
        .. Frozen(ImmutableArray.Create(data), []),
        .. Sliced(new ArraySegment<int>(data), new ArraySegment<int>(data, 0, 0)),
        .. Gridded(new[,] { { 1, 2 }, { 5, 6 } }, new int[0, 0]),
        .. Linked(new LinkedList<int>(data), new LinkedList<int>()),
        .. Wrapped(new Collection<int>([.. data]), new Collection<int>()),
    ];

    private static Scenario[] Linked(LinkedList<int> linked, LinkedList<int> none) =>
    [
        new("linked-list-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First(); } catch (InvalidOperationException) { return -1; } }),
        new("linked-list-lambda-throws", Gate.NoMore, () =>
            { try { return linked.Where(Test).Count(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static Scenario[] Wrapped(Collection<int> wrapped, Collection<int> none) =>
    [
        new("collection-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First(); } catch (InvalidOperationException) { return -1; } }),
        new("collection-lambda-throws", Gate.NoMore, () =>
            { try { return wrapped.Select(Map).Sum(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static Scenario[] Gridded(int[,] grid, int[,] none) =>
    [
        new("grid-empty-first-throws", Gate.NoMore, () =>
            { try { return none.Cast<int>().First(); } catch (InvalidOperationException) { return -1; } }),
        new("grid-lambda-throws", Gate.NoMore, () =>
            { try { return grid.Cast<int>().Where(Test).Count(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static Scenario[] Sliced(ArraySegment<int> segment, ArraySegment<int> none) =>
    [
        new("segment-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First(); } catch (InvalidOperationException) { return -1; } }),
        new("segment-lambda-throws", Gate.NoMore, () =>
            { try { return segment.Where(Test).Count(); } catch (InvalidOperationException) { return -1; } }),
        new("segment-default-first-throws", Gate.NoMore, () =>
            { try { return default(ArraySegment<int>).First(); } catch (InvalidOperationException) { return -1; } }),
    ];

    // Where binds to ImmutableArrayExtensions; First of an empty one and Sum of a default one reach the array path.
    private static Scenario[] Frozen(ImmutableArray<int> frozen, ImmutableArray<int> none) =>
    [
        new("immutable-array-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First(); } catch (InvalidOperationException) { return -1; } }),
        new("immutable-array-lambda-throws", Gate.NoMore, () =>
            { try { return frozen.Where(Test).Count(); } catch (InvalidOperationException) { return -1; } }),
        new("immutable-array-default-sum-throws", Gate.NoMore, () =>
            { try { return default(ImmutableArray<int>).Sum(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static Scenario[] Texted(string text, string none) =>
    [
        new("string-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First(); } catch (InvalidOperationException) { return -1; } }),
        new("string-lambda-throws", Gate.NoMore, () =>
            { try { return text.Where(Letter).Count(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static bool Letter(char value) => value > 'd' ? throw new InvalidOperationException() : true;

    private static Scenario[] Paired(Dictionary<int, int> pairs, Dictionary<int, int> none) =>
    [
        new("dictionary-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First().Key; } catch (InvalidOperationException) { return -1; } }),
        new("dictionary-lambda-throws", Gate.NoMore, () =>
            { try { return pairs.Where(p => Test(p.Key)).Count(); } catch (InvalidOperationException) { return -1; } }),
        new("keys-empty-first-throws", Gate.NoMore, () =>
            { try { return none.Keys.First(); } catch (InvalidOperationException) { return -1; } }),
        new("keys-lambda-throws", Gate.NoMore, () =>
            { try { return pairs.Keys.Select(Map).Sum(); } catch (InvalidOperationException) { return -1; } }),
        new("values-empty-first-throws", Gate.NoMore, () =>
            { try { return none.Values.First(); } catch (InvalidOperationException) { return -1; } }),
        new("values-lambda-throws", Gate.NoMore, () =>
            { try { return pairs.Values.Where(Test).Count(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static bool Test(int value) => value > 4 ? throw new InvalidOperationException() : true;

    private static int Map(int value) => value > 4 ? throw new InvalidOperationException() : value;

    private static Scenario[] Hashed(HashSet<int> set, HashSet<int> none) =>
    [
        new("hash-set-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First(); } catch (InvalidOperationException) { return -1; } }),
        new("hash-set-empty-max-throws", Gate.NoMore, () =>
            { try { return none.Max(); } catch (InvalidOperationException) { return -1; } }),
        new("hash-set-lambda-throws", Gate.NoMore, () =>
            { try { return set.Where(Test).Count(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static Scenario[] Queued(Queue<int> queue, Queue<int> none) =>
    [
        new("queue-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First(); } catch (InvalidOperationException) { return -1; } }),
        new("queue-lambda-throws", Gate.NoMore, () =>
            { try { return queue.Select(Map).Sum(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static Scenario[] Stacked(Stack<int> stack, Stack<int> none) =>
    [
        new("stack-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First(); } catch (InvalidOperationException) { return -1; } }),
        new("stack-lambda-throws", Gate.NoMore, () =>
            { try { return stack.Select(Map).Sum(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static Scenario[] Derived(Marked marked, Marked none) =>
    [
        new("subclass-list-empty-first-throws", Gate.NoMore, () =>
            { try { return none.First(); } catch (InvalidOperationException) { return -1; } }),
        new("subclass-list-lambda-throws", Gate.NoMore, () =>
            { try { return marked.Where(Test).Count(); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static Scenario[] Walked(Open open) =>
    [
        new("open-list-where-count", Gate.NoMore, () => open.Where(x => x > 2).Count()),
        new("open-list-where-select-sum", Gate.NoMore, () => open.Where(x => x > 2).Select(x => x * 2).Sum()),
        new("open-list-sum", Gate.NoMore, () => open.Sum()),
        new("open-list-first-throws", Gate.NoMore, () =>
            { try { return open.First(x => x > 100); } catch (InvalidOperationException) { return -1; } }),
    ];

    private static Scenario[] Carried(int[] data)
    {
        var rows = Array.ConvertAll(data, x => new { V = x });
        return
        [
            new("carried-where-first-throws", Gate.NoMore, () =>
                { try { return rows.Where(x => x.V > 100).First().V; }
                    catch (InvalidOperationException) { return -1; } }),
            new("carried-select-first-throws", Gate.NoMore, () =>
                { try { return data.Select(x => new { V = x })
                    .First(y => y.V > 100).V; } catch (InvalidOperationException) { return -1; } }),
            new("carried-hidden-first-throws", Gate.NoMore, () =>
                { try { return data.Select(x => new { x })
                    .Select(a => a.x).First(v => v > 100); } catch (InvalidOperationException) { return -1; } }),
        ];
    }
}
