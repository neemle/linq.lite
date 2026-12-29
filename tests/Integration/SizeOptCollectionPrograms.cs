namespace LinqLite.Integration.Tests;

// The same comparison over collections that are neither T[] nor List<T>, one of each with a subclass that is an IList.
internal static class SizeOptCollectionPrograms
{
    // Each type with the factory of the source: the bare terminals run over all, the chains over the first five.
    private static readonly (string Make, string Type)[] Roots =
    [
        ("Set", "HashSet<int>"), ("Held", "Bag"), ("Queued", "Queue<int>"),
        ("Values", "Dictionary<int, int>.ValueCollection"), ("Ruled", "Ruler"),
        ("Stacked", "Stack<int>"), ("Sorted", "SortedSet<int>"), ("Linked", "LinkedList<int>"),
    ];

    private const int Chained = 5;

    // W is a Where, v a Select to int, s a Select to string, K a Skip, T a Take.
    private static readonly string[] Chains =
    [
        "W", "v", "s", "WW", "Wv", "Ws", "vW", "vv", "vs", "sW", "sv", "ss", "vss", "vsv", "Wsv", "WWs", "WK", "vT",
        "KT", "WKv",
    ];

    private static readonly string[] Ends = [.. SizeOptPrograms.Deferred, "ToList()", "ToArray()"];

    private const string Support = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine("size-optimised " + (AppContext.TryGetSwitch(
            "System.Linq.Enumerable.IsSizeOptimized", out var on) && on));
        Chains.Run();
        Console.WriteLine("runs " + (Note.Runs > 0) + ", differences " + Note.Differences);

        static class Make
        {
            public static (HashSet<int>, Action) Set(string state)
            {
                HashSet<int> made = state == "subclass" ? new IndexedSet() : new HashSet<int>(Items(state));
                return (made, () => made.Add(99));
            }

            public static (Bag, Action) Held(string state)
            {
                Bag made = state == "subclass" ? new IndexedBag(Items(state)) : new Bag(Items(state));
                return (made, () => made.Items.Add(99));
            }

            public static (Ruler, Action) Ruled(string state)
            {
                var made = new Ruler(Items(state));
                return (made, () => made.Items.Add(99));
            }

            public static (Queue<int>, Action) Queued(string state)
            {
                var made = new Queue<int>(Items(state));
                return (made, () => made.Enqueue(99));
            }

            public static (Dictionary<int, int>.ValueCollection, Action) Values(string state)
            {
                var made = new Dictionary<int, int>();
                foreach (var item in Items(state)) made.Add(item, item);
                return (made.Values, () => made.Add(99, 99));
            }

            public static (Stack<int>, Action) Stacked(string state)
            {
                var made = new Stack<int>(Items(state));
                return (made, () => made.Push(99));
            }

            public static (SortedSet<int>, Action) Sorted(string state)
            {
                var made = new SortedSet<int>(Items(state));
                return (made, () => made.Add(99));
            }

            public static (LinkedList<int>, Action) Linked(string state)
            {
                var made = new LinkedList<int>(Items(state));
                return (made, () => made.AddLast(99));
            }

            private static int[] Items(string state) => state switch
            {
                "empty" => [],
                "one" => [1],
                _ => [1, 2, 3, 4, 5],
            };
        }

        class Bag : IEnumerable<int>
        {
            public Bag(int[] items) => Items = [.. items];

            public List<int> Items { get; }

            public IEnumerator<int> GetEnumerator() => Items.GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        class IndexedBag : Bag, IList<int>
        {
            public IndexedBag(int[] items) : base(items) { }

            public int Count => Items.Count;
            public bool IsReadOnly => true;
            public int this[int index] { get => Items[index] * 100; set => throw new NotSupportedException(); }
            public bool Contains(int item) => item == 3;
            public int IndexOf(int item) => Items.IndexOf(item);
            public void CopyTo(int[] array, int arrayIndex) => Items.CopyTo(array, arrayIndex);
            public void Add(int item) => throw new NotSupportedException();
            public void Clear() => throw new NotSupportedException();
            public void Insert(int index, int item) => throw new NotSupportedException();
            public bool Remove(int item) => throw new NotSupportedException();
            public void RemoveAt(int index) => throw new NotSupportedException();
        }

        class Ruler : IndexedBag
        {
            public Ruler(int[] items) : base(items) { }
        }

        class IndexedSet : HashSet<int>, IList<int>
        {
            public IndexedSet() : base(new[] { 1, 2, 3 }) { }

            public int this[int index] { get => (index + 1) * 100; set => throw new NotSupportedException(); }
            public int IndexOf(int item) => -1;
            public void Insert(int index, int item) => throw new NotSupportedException();
            public void RemoveAt(int index) => throw new NotSupportedException();
        }

        static class Note
        {
            private static readonly List<string> Trace = [];
            private static int calls;
            private static int raiseAt;
            private static int changeAt;
            private static Action? change;

            public static int Runs;
            public static int Differences;

            public static T Of<T>(string name, T value)
            {
                Trace.Add(name + "(" + value + ")");
                calls++;
                if (calls == raiseAt) throw new FormatException();
                if (calls == changeAt) change?.Invoke();
                return value;
            }

            public static void Over<TSource>(string id, int count, Func<string, (TSource, Action)> make,
                Func<TSource, int, int, int, object?> fluent, Func<TSource, int, int, int, object?> written)
            {
                (int, int, int)[] numbers = count == 0
                    ? [(0, 0, 0), (2, 0, 0), (9, 0, 0), (-1, 0, 0)]
                    : [(0, 1, 3), (1, 0, 2), (0, 2, 1), (1, -1, 9), (0, 7, 0), (2, 1, int.MaxValue)];
                foreach (var state in new[] { "empty", "one", "five", "subclass" })
                    foreach (var (raise, changed) in new[] { (0, 0), (2, 0), (0, 1), (0, 2), (0, 4) })
                        foreach (var (n, k, t) in numbers)
                        {
                            var one = Once(raise, changed, () => fluent(Source(make, state), n, k, t));
                            var other = Once(raise, changed, () => written(Source(make, state), n, k, t));
                            Runs++;
                            if (one != other && ++Differences <= 40)
                            {
                                Console.WriteLine(id + " " + state + " raise " + raise + " change " + changed + " "
                                    + (n, k, t) + "\n  generated " + one + "\n  library   " + other);
                            }
                        }
            }

            private static TSource Source<TSource>(Func<string, (TSource, Action)> make, string state)
            {
                var (source, mutate) = make(state);
                change = mutate;
                return source;
            }

            private static string Once(int raise, int changed, Func<object?> chain)
            {
                (calls, raiseAt, changeAt) = (0, raise, changed);
                Trace.Clear();
                string result;
                try { result = Text(chain()); }
                catch (Exception raised)
                {
                    result = raised.GetType().Name + " " + (raised as ArgumentException)?.ParamName;
                }

                return result + " after " + string.Join(" ", Trace);
            }

            private static string Text(object? value) => value is IEnumerable items and not string
                ? value.GetType().Name + Room(value) + " " + string.Join(",", items.Cast<object?>())
                : value?.ToString() ?? "null";

            private static string Room(object value) => value switch
            {
                List<int> numbers => " of " + numbers.Capacity,
                List<string> texts => " of " + texts.Capacity,
                _ => string.Empty,
            };
        }
        """;

    public static string Source()
    {
        var calls = new List<string>();
        var methods = new List<string>();
        foreach (var (make, type) in Roots)
        {
            // Contains and ToArray are members of these collections; a type argument makes the call System.Linq's.
            foreach (var end in SizeOptPrograms.Ends(string.Empty))
            {
                var called = end.Replace("Contains(", "Contains<int>(").Replace("ToArray(", "ToArray<int>(");
                Add(make, type, string.Empty, "source." + SizeOptPrograms.End(string.Empty, called),
                    SizeOptPrograms.Called("source", SizeOptPrograms.End(string.Empty, called)));
            }
        }

        foreach (var (make, type) in Roots.Take(Chained))
        {
            foreach (var chain in Chains)
            {
                foreach (var end in Ends)
                {
                    var fluent = "source";
                    var written = "source";
                    for (var at = 0; at < chain.Length; at++)
                    {
                        var link = SizeOptPrograms.Link(chain[at], chain, at);
                        fluent += "." + link;
                        written = SizeOptPrograms.Called(written, link);
                    }

                    var ending = SizeOptPrograms.End(chain, end);
                    Add(make, type, chain, fluent + "." + ending, SizeOptPrograms.Called(written, ending));
                }
            }
        }

        return Support + "\n\nstatic class Chains\n{\n    public static void Run()\n    {\n"
            + string.Join("\n", calls) + "\n    }\n\n" + string.Join("\n\n", methods) + "\n}\n";

        void Add(string make, string type, string chain, string fluent, string written)
        {
            var name = "C" + calls.Count;
            var parameters = "(" + type + " source, int n, int k, int t) => ";
            var counted = chain.Count(letter => letter is 'K' or 'T');
            calls.Add("        Note.Over<" + type + ">(\"" + make + " " + chain + " " + calls.Count + "\", "
                + counted + ", Make." + make + ", " + name + "_fluent, " + name + "_static);");
            methods.Add("    private static object? " + name + "_fluent" + parameters + fluent + ";");
            methods.Add("    private static object? " + name + "_static" + parameters + written + ";");
        }
    }
}
