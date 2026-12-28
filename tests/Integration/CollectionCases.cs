using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

internal static class CollectionCases
{
    // Bare re-implements the walk, Indexed is an IList<T> whose indexer and count the reference reads.
    private static string Subclasses(string type) => $$"""
        class Bare : {{type}}<int>, IEnumerable<int>
        {
            public Bare(IEnumerable<int> values) : base(values) { }

            IEnumerator<int> IEnumerable<int>.GetEnumerator() => H.Walk("bare", [5, 1, 4]);
        }

        class Plain : {{type}}<int>
        {
            public Plain(IEnumerable<int> values) : base(values) { }
        }

        class Indexed : {{type}}<int>, IList<int>
        {
            private readonly List<int> list;

            public Indexed(params int[] values) : base(values) => list = [.. values, 9];

            int ICollection<int>.Count => list.Count;

            bool ICollection<int>.IsReadOnly => false;

            public int this[int index] { get => list[index]; set => list[index] = value; }

            public int IndexOf(int item) => list.IndexOf(item);

            public void Insert(int index, int item) => list.Insert(index, item);

            public void RemoveAt(int index) => list.RemoveAt(index);

            void ICollection<int>.Add(int item) => list.Add(item);

            void ICollection<int>.Clear() => list.Clear();

            bool ICollection<int>.Contains(int item) => list.Contains(item);

            void ICollection<int>.CopyTo(int[] array, int index) => list.CopyTo(array, index);

            bool ICollection<int>.Remove(int item) => list.Remove(item);

            IEnumerator<int> IEnumerable<int>.GetEnumerator() => H.Walk("indexed", list);
        }
        """;

    private static CollectionRoot Walked(bool exact, bool holdsCount) =>
        new(string.Empty, string.Empty, CollectionWalk.Enumerator, "Count", exact, holdsCount);

    private static string[] Makers(string type, string emptied) =>
    [
        "() => new " + type + "<int>(new[] { 1, 2, 3, 4, 5 })",
        "() => new " + type + "<int>(new[] { 3 })",
        "() => new " + type + "<int>()",
        "() => { var a = new " + type + "<int>(new[] { 1, 2, 3 }); " + emptied + "; return a; }",
        "() => new Plain([1, 2, 3, 4])",
        "() => new Bare([1, 2])",
        "() => new Indexed(1, 2, 3, 4)",
        "() => new Indexed()",
        "() => null!",
    ];

    public static CollectionCase HashSet { get; } = new(
        "HashSet",
        "HashSet<int>",
        "int",
        "3",
        Makers("HashSet", "foreach (var x in new[] { 1, 2, 3 }) a.Remove(x)"),
        ["a => a.Add(100)", "a => a.Remove(2)", "a => a.Clear()"],
        Subclasses("HashSet"),
        Walked(false, true));

    public static CollectionCase Queue { get; } = new(
        "Queue",
        "Queue<int>",
        "int",
        "3",
        Makers("Queue", "a.Clear()"),
        ["a => a.Enqueue(100)", "a => a.TryDequeue(out _)", "a => a.Clear()"],
        Subclasses("Queue"),
        Walked(false, false));

    public static CollectionCase Stack { get; } = new(
        "Stack",
        "Stack<int>",
        "int",
        "3",
        Makers("Stack", "a.Clear()"),
        ["a => a.Push(100)", "a => a.TryPop(out _)", "a => a.Clear()"],
        Subclasses("Stack"),
        Walked(false, false));

    private const string Fill = """
        static class D
        {
            public static readonly Dictionary<int, int> Shared = new();

            public static Dictionary<int, int> Of(params int[] keys)
            {
                Shared.Clear();
                foreach (var key in keys) Shared.Add(key, key + 1);
                return Shared;
            }

            public static Dictionary<int, int> Emptied()
            {
                Of(1, 2, 3);
                foreach (var key in new[] { 1, 2, 3 }) Shared.Remove(key);
                return Shared;
            }
        }

        class Bare(IDictionary<int, int> pairs) : Dictionary<int, int>(pairs), IEnumerable<KeyValuePair<int, int>>
        {
            IEnumerator<KeyValuePair<int, int>> IEnumerable<KeyValuePair<int, int>>.GetEnumerator() =>
                H.Walk("bare", new KeyValuePair<int, int>[] { new(5, 6), new(1, 2) });
        }

        class Plain(IDictionary<int, int> pairs) : Dictionary<int, int>(pairs);
        """;

    private static readonly string[] Refilled = ["D.Shared.Add(100, 1)", "D.Shared.Remove(2)", "D.Shared.Clear()"];

    private static CollectionCase View(string name) => new(
        name + "Collection",
        "Dictionary<int, int>." + name + "Collection",
        "int",
        "3",
        [
            "() => D.Of(1, 2, 3, 4, 5)." + name + "s", "() => D.Of(3)." + name + "s", "() => D.Of()." + name + "s",
            "() => D.Emptied()." + name + "s", "() => null!",
        ],
        [.. Refilled.Select(change => "_ => " + change)],
        Fill,
        Walked(true, true));

    public static CollectionCase Dictionary { get; } = new(
        "Dictionary",
        "Dictionary<int, int>",
        "KeyValuePair<int, int>",
        "new KeyValuePair<int, int>(3, 4)",
        [
            "() => D.Of(1, 2, 3, 4, 5)", "() => D.Of(3)", "() => D.Of()", "() => D.Emptied()",
            "() => new Plain(D.Of(1, 2, 3, 4))", "() => new Bare(D.Of(1, 2))", "() => null!",
        ],
        ["a => a.Add(100, 1)", "a => a.Remove(2)", "a => a.Clear()"],
        Fill,
        Walked(false, true));

    public static CollectionCase Text { get; } = new(
        "String",
        "string",
        "char",
        "'d'",
        ["() => \"abcdefghijklmn\"", "() => \"d\"", "() => \"\"", "() => null!"],
        [],
        string.Empty,
        new CollectionRoot("string", string.Empty, CollectionWalk.Index, "Length", true, false));

    // Every other terminal of a bare ImmutableArray<T> binds to ImmutableArrayExtensions, which loops over the array.
    public static CollectionCase Immutable { get; } = new(
        "ImmutableArray",
        "ImmutableArray<int>",
        "int",
        "3",
        [
            "() => ImmutableArray.Create(1, 2, 3, 4, 5, 6, 7, 8, 9, 10)", "() => ImmutableArray.Create(3)",
            "() => ImmutableArray<int>.Empty", "() => default",
        ],
        [],
        string.Empty,
        new CollectionRoot("ImmutableArray<{0}>", string.Empty, CollectionWalk.Immutable, "Count", true, true),
        [TerminalKind.CountPredicate, TerminalKind.Sum, TerminalKind.Min, TerminalKind.Max]);

    public static CollectionCase Segment { get; } = new(
        "ArraySegment",
        "ArraySegment<int>",
        "int",
        "3",
        [
            "() => new(new[] { 90, 1, 2, 3, 4, 5, 6, 7, 91 }, 1, 7)", "() => new(new[] { 90, 3, 91 }, 1, 1)",
            "() => new(new[] { 90, 91 }, 1, 0)", "() => default",
        ],
        ["a => a.Array![a.Offset] = 100", "a => a.Array![a.Offset + a.Count - 1] = 104"],
        string.Empty,
        new CollectionRoot("ArraySegment<{0}>", string.Empty, CollectionWalk.Segment, "Count", true, true));

    private const string Lists = """
        class Mine : List<int>;

        class Own : Mine, IList<int>
        {
            int ICollection<int>.Count => base.Count == 0 ? 0 : base.Count - 1;

            int IList<int>.this[int index] { get => base[index] * 10 + 7; set => base[index] = value; }

            IEnumerator<int> IEnumerable<int>.GetEnumerator() => H.Walk("own", [6, 2, 5]);
        }

        class Below : Mine, ICollection<int>
        {
            int ICollection<int>.Count => -1;
        }
        """;

    public static CollectionCase Derived { get; } = new(
        "DerivedList",
        "Mine",
        "int",
        "3",
        [
            "() => new Mine { 1, 2, 3, 4, 5, 6, 7 }", "() => new Mine { 3 }", "() => new Mine()",
            "() => new Own { 1, 2, 3, 4 }", "() => new Own()",
            "() => new Below { 1 }", "() => null!",
        ],
        ["a => a.Add(100)", "a => a.RemoveAt(0)", "a => a.Clear()"],
        Lists,
        new CollectionRoot("List<{0}>", string.Empty, CollectionWalk.Interface, "Count", true, true));

    private const string Based = """
        static class Based
        {
            public static int[,] Of(params int[] values)
            {
                var all = (int[,])Array.CreateInstance(typeof(int), [2, values.Length / 2], [-1, 5]);
                for (var at = 0; at < values.Length; at++)
                    all[at / (values.Length / 2) - 1, at % (values.Length / 2) + 5] = values[at];
                return all;
            }
        }
        """;

    private static readonly string[] Planes =
    [
        "() => new[,] { { 1, 2, 3 }, { 4, 5, 6 } }", "() => new[,] { { 3 } }", "() => new int[0, 3]",
        "() => new int[2, 0]", "() => Based.Of(1, 2, 3, 4, 5, 6)", "() => null!",
    ];

    private static readonly string[] Cubes =
        ["() => new[,,] { { { 1, 2 }, { 3, 4 } }, { { 5, 6 }, { 7, 8 } } }", "() => new int[2, 0, 4]"];

    private static readonly string[] Mixed =
    [
        "() => new object?[,] { { 1, \"x\", 2 }, { null, 4, 5L }, { 6, 7, 8 } }",
        "() => new object?[,] { { null, \"x\" } }", "() => new object?[0, 0]",
    ];

    private static CollectionCase Grid(string type, string method, bool filters, string[] makers, string change) => new(
        type + "." + method,
        type,
        "int",
        "3",
        makers,
        [change],
        Based,
        new CollectionRoot(type, string.Empty, CollectionWalk.Grid, "Length", true, false),
        null,
        new SourceCall(method, new Location(1, string.Empty, string.Empty), type[..type.IndexOf('[')], filters));

    public static CollectionCase Sorted { get; } = new(
        "SortedSet",
        "SortedSet<int>",
        "int",
        "3",
        [
            .. Makers("SortedSet", "a.Clear()"),
            "() => new SortedSet<int>(new[] { 1, 2, 3, 4, 5, 6 }).GetViewBetween(2, 5)",
        ],
        ["a => a.Add(3)", "a => a.Remove(3)", "a => a.Clear()"],
        Subclasses("SortedSet"),
        Walked(false, true));

    public static CollectionCase Linked { get; } = new(
        "LinkedList",
        "LinkedList<int>",
        "int",
        "3",
        Makers("LinkedList", "a.Clear()"),
        ["a => a.AddLast(100)", "a => a.RemoveFirst()", "a => a.Clear()"],
        Subclasses("LinkedList"),
        Walked(false, true));

    private static CollectionCase Frozen(string name, CollectionWalk walk) => new(
        "Immutable" + name,
        "Immutable" + name + "<int>",
        "int",
        "3",
        [
            "() => Immutable" + name + ".Create(1, 2, 3, 4, 5, 6, 7)", "() => Immutable" + name + ".Create(3)",
            "() => Immutable" + name + "<int>.Empty", "() => null!",
        ],
        [],
        string.Empty,
        new CollectionRoot(string.Empty, string.Empty, walk, "IsEmpty", true, true));

    private static CollectionRoot Interface(bool exact, bool holdsCount) =>
        new(string.Empty, string.Empty, CollectionWalk.Interface, string.Empty, exact, holdsCount);

    public static CollectionCase Boxed { get; } = new(
        "Collection",
        "System.Collections.ObjectModel.Collection<int>",
        "int",
        "3",
        ["() => new(new List<int> { 1, 2, 3, 4, 5 })", "() => new(new[] { 3 })", "() => new()", "() => null!"],
        ["a => a.Add(100)", "a => a.RemoveAt(0)", "a => a.Clear()"],
        string.Empty,
        Interface(true, true));

    private const string Walking = """

        class Walks(IDictionary<int, int> pairs)
            : System.Collections.Concurrent.ConcurrentDictionary<int, int>(pairs), IEnumerable<KeyValuePair<int, int>>
        {
            IEnumerator<KeyValuePair<int, int>> IEnumerable<KeyValuePair<int, int>>.GetEnumerator() =>
                H.Walk("walks", new KeyValuePair<int, int>[] { new(5, 6), new(1, 2) });
        }
        """;

    public static CollectionCase Concurrent { get; } = new(
        "ConcurrentDictionary",
        "System.Collections.Concurrent.ConcurrentDictionary<int, int>",
        "KeyValuePair<int, int>",
        "new KeyValuePair<int, int>(3, 4)",
        [
            "() => new(D.Of(1, 2, 3, 4, 5))", "() => new(D.Of(3))", "() => new()", "() => new Walks(D.Of(1, 2))",
            "() => null!",
        ],
        ["a => a.TryAdd(100, 1)", "a => a.TryRemove(2, out _)", "a => a.Clear()"],
        Fill + Walking,
        Interface(false, true));

    public static CollectionCase ReadOnly { get; } = Boxed with
    {
        Name = "ReadOnlyCollection",
        Type = "System.Collections.ObjectModel.ReadOnlyCollection<int>",
        Makers =
        [
            "() => new(new List<int> { 1, 2, 3, 4, 5 })", "() => new(new[] { 3 })", "() => new(new List<int>())",
            "() => null!",
        ],
        Changes = [],
    };

    private const string Users = """
        class Open(params int[] values) : IEnumerable<int>
        {
            public virtual IEnumerator<int> GetEnumerator() => H.Walk("open", values);

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        sealed class Closed(params int[] values) : Open(values)
        {
            public override IEnumerator<int> GetEnumerator() => H.Walk("closed", [8, 3, 2, 5]);
        }

        readonly struct Value(int[] values) : IReadOnlyCollection<int>
        {
            public int Count => values.Length;

            public IEnumerator<int> GetEnumerator() => H.Walk("value", values);

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        class Holding(params int[] values) : Open(values), IList<int>
        {
            private readonly List<int> list = [.. values, 9];

            public int Count => list.Count;

            public bool IsReadOnly => false;

            public int this[int index] { get => list[index]; set => list[index] = value; }

            public int IndexOf(int item) => list.IndexOf(item);

            public void Insert(int index, int item) => list.Insert(index, item);

            public void RemoveAt(int index) => list.RemoveAt(index);

            public void Add(int item) => list.Add(item);

            public void Clear() => list.Clear();

            public bool Contains(int item) => list.Contains(item);

            public void CopyTo(int[] array, int index) => list.CopyTo(array, index);

            public bool Remove(int item) => list.Remove(item);
        }
        """;

    public static CollectionCase Open { get; } = new(
        "Open",
        "Open",
        "int",
        "3",
        [
            "() => new Open(1, 2, 3, 4, 5)", "() => new Open()", "() => new Closed()", "() => new Holding(4, 5, 6)",
            "() => new Holding()", "() => null!",
        ],
        [],
        Users,
        Interface(false, false));

    public static CollectionCase Closed { get; } = Open with
    {
        Name = "Closed",
        Type = "Closed",
        Makers = ["() => new Closed()", "() => null!"],
        Sample = Interface(true, false),
    };

    public static CollectionCase Value { get; } = Open with
    {
        Name = "Value",
        Type = "Value",
        Makers = ["() => new Value([1, 2, 3, 4])", "() => new Value([])"],
        Sample = Interface(true, false),
    };

    private const string Counting = """
        static class Long
        {
            public static int[] Of(int length)
            {
                var values = new int[length];
                for (var at = 0; at < length; at++) values[at] = at * 7 % 41;
                return values;
            }
        }
        """;

    private static string[] Lengthed(string made) =>
    [
        .. new[] { 0, 1, 2, 5, 9, 17, 40 }
            .Select(length => "() => " + made.Replace("@", "Long.Of(" + length + ")", StringComparison.Ordinal)),
        "() => null!",
    ];

    // Sources long enough for a window to begin and end inside them: an IList<T> of the framework and of the user's
    // own, whose indexer holds one more element than its walk, and an IEnumerable<T> of each.
    public static IReadOnlyList<CollectionCase> Lengthy { get; } =
    [
        Boxed with
        {
            Makers = Lengthed("new(new List<int>(@))"),
            Changes = ["a => a.Add(100)", "a => a.RemoveAt(0)"],
            Declarations = Counting,
        },
        Open with
        {
            Name = "Holding",
            Type = "Holding",
            Makers = Lengthed("new Holding(@)"),
            Changes = ["a => a.RemoveAt(0)"],
            Declarations = Users + "\n" + Counting,
        },
        Open with { Makers = Lengthed("new Open(@)"), Declarations = Users + "\n" + Counting },
        HashSet with
        {
            Makers = Lengthed("new(@)"),
            Changes = ["a => a.Add(100)"],
            Declarations = Counting,
        },
    ];

    public static IReadOnlyList<CollectionCase> All { get; } =
    [
        HashSet, Queue, Stack, View("Key"), View("Value"), Dictionary, Text, Immutable, Segment, Derived, Sorted,
        Linked, Frozen("List", CollectionWalk.Disposed), Frozen("HashSet", CollectionWalk.Disposed), Boxed,
        Open, Closed, Value, Concurrent, ReadOnly,
        Grid("int[,]", "Cast", false, Planes, "a => a[a.GetLowerBound(0), a.GetUpperBound(1)] = 100"),
        Grid("int[,]", "OfType", false, Planes, "a => a[a.GetUpperBound(0), a.GetUpperBound(1)] = 100"),
        Grid("int[,,]", "Cast", false, Cubes, "a => a[1, 0, 1] = 100"),
        Grid("object?[,]", "OfType", true, Mixed, "a => a[1, 1] = \"late\""),
    ];
}
