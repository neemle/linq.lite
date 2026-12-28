using Xunit;

namespace LinqLite.Integration.Tests;

// The size of a root is a number also where its walk asks IsEmpty: every chain over every root compiles and answers.
public sealed class RootDefaultIfEmptyTests
{
    private const string Roots = """
        var hashed = System.Collections.Immutable.ImmutableHashSet.Create(1, 2, 3);
        var unhashed = System.Collections.Immutable.ImmutableHashSet<int>.Empty;
        IEnumerable<int> hidden = new int[0];
        HashSet<int>[] sets = { new(), new() { 1, 2, 3 } };
        Queue<int>[] queues = { new(), new(new[] { 1, 2, 3 }) };
        Stack<int>[] stacks = { new(), new(new[] { 1, 2, 3 }) };
        SortedSet<int>[] sorted = { new(), new() { 1, 2, 3 } };
        LinkedList<int>[] linked = { new(), new(new[] { 1, 2, 3 }) };
        Dictionary<int, int>[] maps = { new(), new() { [1] = 1, [2] = 2 } };
        System.Collections.Immutable.ImmutableList<int>[] frozen =
            { System.Collections.Immutable.ImmutableList<int>.Empty,
                System.Collections.Immutable.ImmutableList.Create(1, 2, 3) };
        System.Collections.Immutable.ImmutableArray<int>[] views =
            { System.Collections.Immutable.ImmutableArray<int>.Empty,
                System.Collections.Immutable.ImmutableArray.Create(1, 2, 3) };
        ArraySegment<int>[] segments = { new(new int[0]), new(new[] { 1, 2, 3 }) };
        System.Collections.ObjectModel.Collection<int>[] boxed = { new(), new(new List<int> { 1, 2, 3 }) };
        string[] texts = { "", "abc" };
        int[][,] grids = { new int[0, 0], new[,] { { 1, 2 }, { 3, 4 } } };

        """;

    private static readonly string[] Disposed =
    [
        "unhashed.Where(p).DefaultIfEmpty().ToArray()", "hashed.Where(p).DefaultIfEmpty().ToArray()",
        "unhashed.Where(p).DefaultIfEmpty(7).ToArray()", "hashed.Where(p).DefaultIfEmpty(7).ToArray()",
    ];

    // What the generator leaves to System.Linq over a root that is no array and no list; over an ImmutableArray only
    // the first four. An IEnumerable<int> variable is no root at all.
    private static readonly string[] LeftOverOtherRoots =
    [
        ".Distinct().ToArray()", ".Order().Count()", ".OrderBy(x => x).ToArray()", ".OrderBy(x => x).Last()",
        ".Distinct().Count()", ".Distinct().ToList()", ".Where(p).Union(a).ToArray()", ".Select(f).Except(a).ToList()",
        ".Select(f).DefaultIfEmpty(7).ToArray()", ".Select(f).OrderByDescending(x => x).First()",
        ".Select(f).GroupBy(x => x % 2).Count()",
    ];

    private static readonly string[] Sources =
    [
        "unhashed", "hashed", "sets[0]", "sets[1]", "queues[0]", "queues[1]", "stacks[0]", "stacks[1]",
        "sorted[0]", "sorted[1]", "linked[0]", "linked[1]", "maps[0].Keys", "maps[1].Keys", "maps[0].Values",
        "maps[1].Values", "frozen[0]", "frozen[1]", "views[0]", "views[1]", "segments[0]", "segments[1]",
        "boxed[0]", "boxed[1]", "texts[0].Select(c => (int)c)", "texts[1].Select(c => (int)c)", "hidden", "none",
        "a", "l", "grids[0].Cast<int>()", "grids[1].Cast<int>()",
    ];

    private static readonly string[] Links =
    [
        ".Where(p).DefaultIfEmpty().ToArray()", ".Select(f).DefaultIfEmpty(7).ToArray()",
        ".Where(p).DefaultIfEmpty().ToList()", ".Where(p).Reverse().ToArray()", ".Distinct().ToArray()",
        ".Where(p).Union(a).ToArray()", ".Select(f).Except(a).ToList()",
    ];

    private static readonly string[] Others =
    [
        ".Where(p).DefaultIfEmpty().Count()", ".Where(p).DefaultIfEmpty().Last()", ".Distinct().Count()",
        ".Distinct().ToList()", ".Concat(hidden).Count()", ".Concat(hidden).ToList()", ".Concat(a).Sum()",
        ".Append(7).ToArray()", ".Append(7).Count()", ".Where(p).Any()", ".Any()", ".ToArray()",
    ];

    // Each prints what System.Linq asks of it: an enumeration, its end and every read of a count.
    private const string Unsized = """
        System.Collections.Concurrent.ConcurrentQueue<int>[] queues = { new(), new(new[] { 1, 2, 3 }) };
        Bag[] bags = { new(), new(1, 2, 3) };
        Shut[] shut = { new(), new(1, 2, 3) };
        Counted[] counted = { new(), new(1, 2, 3) };
        Listing[] listings = { new(), new(1, 2, 3) };
        List<string>[] words = { new(), new() { "w" } };

        """;

    private const string Types = """

        class Bag : IEnumerable<int>
        {
            protected readonly List<int> Items;

            public Bag(params int[] items) => Items = new List<int>(items);

            public IEnumerator<int> GetEnumerator()
            {
                Console.Write("open ");
                try
                {
                    foreach (var item in Items) yield return item;
                }
                finally
                {
                    Console.Write("close ");
                }
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        sealed class Shut : Bag
        {
            public Shut(params int[] items) : base(items) { }
        }

        class Counted : Bag, ICollection<int>, IReadOnlyCollection<int>
        {
            public Counted(params int[] items) : base(items) { }

            public int Count { get { Console.Write("count "); return Items.Count; } }
            public bool IsReadOnly => true;
            public void Add(int item) => throw new NotSupportedException();
            public void Clear() => throw new NotSupportedException();
            public bool Contains(int item) => Items.Contains(item);
            public void CopyTo(int[] array, int index) { Console.Write("copy "); Items.CopyTo(array, index); }
            public bool Remove(int item) => throw new NotSupportedException();
        }

        class Listing : Counted, IList<int>
        {
            public Listing(params int[] items) : base(items) { }

            public int this[int index]
            {
                get { Console.Write("at" + index + " "); return Items[index]; }
                set => throw new NotSupportedException();
            }

            public int IndexOf(int item) => Items.IndexOf(item);
            public void Insert(int index, int item) => throw new NotSupportedException();
            public void RemoveAt(int index) => throw new NotSupportedException();
        }

        static class Wide
        {
            public static object[] Array<T>(List<T> list) where T : class =>
                list.Where<object>(x => x is null).DefaultIfEmpty("n").ToArray();
        }

        """;

    // The chain Types itself writes, at Wide.Array.
    private const string InTypes = "list.Where<object>(x => x is null).DefaultIfEmpty(\"n\").ToArray()";

    private static readonly string[] Foreign =
    [
        "queues[0]", "queues[1]", "bags[0]", "bags[1]", "shut[0]", "shut[1]", "counted[0]", "counted[1]",
        "listings[0]", "listings[1]", "default(ArraySegment<int>)",
    ];

    private static readonly string[] Defaulted =
    [
        ".Where(p).DefaultIfEmpty().ToArray()", ".Where(p).DefaultIfEmpty(7).ToArray()",
        ".Where(x => false).DefaultIfEmpty(7).ToArray()", ".Select(f).Where(p).DefaultIfEmpty(7).ToArray()",
        ".Where(p).Select(f).DefaultIfEmpty(7).ToArray()", ".Where(p).DefaultIfEmpty(7).ToList()",
        ".Where(p).DefaultIfEmpty(7).Count()", ".Where(p).DefaultIfEmpty(7).Any()",
        ".Where(p).DefaultIfEmpty(7).First()", ".Where(p).DefaultIfEmpty(7).Last()",
        ".Where(p).DefaultIfEmpty(7).ElementAt(0)",
    ];

    private static readonly string[] Sized =
    [
        ".Where(p).Reverse().ToArray()", ".Where(p).Distinct().ToArray()", ".Select(f).ToArray()",
        ".Select(f).ToList()", ".Select(f).Count()", ".Select(f).ElementAt(^1)", ".Concat(a).ToArray()",
        ".Append(7).ToArray()", ".Prepend(7).ToList()", ".ToArray()", ".ToList()", ".Count()", ".Any()",
    ];

    private static readonly string[] SortedAndGrouped =
    [
        ".Order().Count()", ".OrderBy(x => x).ToArray()", ".OrderBy(x => x).Last()",
        ".Where(p).OrderBy(x => x).ToList()", ".Select(f).OrderByDescending(x => x).First()",
        ".Where(p).GroupBy(x => x % 2).ToArray()", ".Select(f).GroupBy(x => x % 2).Count()",
    ];

    [Fact]
    public void SortingAndGroupingOverEveryRootAnswerAsSystemLinqDoes()
    {
        OverRoots(Chains(Sources, SortedAndGrouped).ToList());
    }

    [Fact]
    public void DefaultIfEmptyOverACollectionWithoutASizeOfItsOwnAnswersAsSystemLinqDoes()
    {
        var chains = Chains(Foreign, Defaulted)
            .Append("Wide.Array(words[0])")
            .Append("Wide.Array(words[1])");

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Unsized) + Types, "DefaultIfEmpty");
    }

    [Fact]
    public void TheOtherBuildersOverACollectionWithoutASizeOfItsOwnAnswerAsSystemLinqDoes()
    {
        var chains = Chains(["queues[0]", "queues[1]", "bags[0]", "bags[1]", "counted[1]", "listings[1]"], Sized)
            .ToList();
        // A bare terminal over a source that is no collection.
        var left = Chains(["queues[0]", "queues[1]", "bags[0]", "bags[1]"], [".ToList()", ".Count()", ".Any()"])
            .Concat(Chains(["bags[0]", "bags[1]"], [".ToArray()"]))
            .ToList();

        // A ConcurrentQueue has a ToArray of its own.
        var ofTheQueue = Chains(["queues[0]", "queues[1]"], [".ToArray()"]);

        Parity.Intercepted(
            LaterOperatorPrograms.Wrap(chains, Unsized) + Types,
            chains: chains.Except(left).Except(ofTheQueue).Append(InTypes),
            left: [.. left.Select(chain => Parity.Left(chain, "LinkOutsideUnitTable"))]);
    }

    [Fact]
    public void DefaultIfEmptyToArrayOverAnImmutableHashSetIsInterceptedAndAnswersAsSystemLinqDoes() =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(Disposed, Roots), "DefaultIfEmpty");

    [Fact]
    public void DefaultIfEmptyOverEveryRootAnswersAsSystemLinqDoes()
    {
        OverRoots(Chains(Sources, Links).ToList());
    }

    [Fact]
    public void TheOtherUsesOfTheSizeOfAnImmutableHashSetAnswerAsSystemLinqDoes()
    {
        OverRoots(Chains(["unhashed", "hashed"], Others).ToList());
    }

    private static void OverRoots(IReadOnlyList<string> chains)
    {
        var left = chains.Select(chain => (Chain: chain, Reason: Reason(chain))).Where(row => row.Reason is not null)
            .ToList();

        var taken = chains.Except(left.Select(row => row.Chain)).ToList();

        Parity.Intercepted(
            LaterOperatorPrograms.Wrap(chains, Roots),
            chains: taken.Select(AfterTheRoot),
            left: [.. left.Select(row => Parity.Left(AfterTheRoot(row.Chain), row.Reason!))],
            links: taken.Sum(Parity.Links));
    }

    // Cast is a root of its own, with a call site of its own: the report names the chain from the link after it.
    private static string AfterTheRoot(string chain) =>
        chain.Replace(".Cast<int>()", string.Empty, StringComparison.Ordinal);

    private static string? Reason(string chain)
    {
        if (chain.StartsWith("hidden.", StringComparison.Ordinal))
        {
            return "RootTypeNotSupported";
        }

        if (new[] { "a.", "l.", "none." }.Any(root => chain.StartsWith(root, StringComparison.Ordinal)))
        {
            return null;
        }

        var left = chain.StartsWith("views[", StringComparison.Ordinal)
            ? LeftOverOtherRoots.Take(4)
            : LeftOverOtherRoots;
        return left.Any(end => chain.EndsWith(end, StringComparison.Ordinal)) ? "LinkOutsideUnitTable" : null;
    }

    private static IEnumerable<string> Chains(IReadOnlyList<string> sources, IReadOnlyList<string> links) =>
        sources.SelectMany(source => links.Select(link => source + link));
}
