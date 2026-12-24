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
        false);

    public static CollectionCase Queue { get; } = new(
        "Queue",
        "Queue<int>",
        "int",
        "3",
        Makers("Queue", "a.Clear()"),
        ["a => a.Enqueue(100)", "a => a.TryDequeue(out _)", "a => a.Clear()"],
        Subclasses("Queue"),
        false);

    public static CollectionCase Stack { get; } = new(
        "Stack",
        "Stack<int>",
        "int",
        "3",
        Makers("Stack", "a.Clear()"),
        ["a => a.Push(100)", "a => a.TryPop(out _)", "a => a.Clear()"],
        Subclasses("Stack"),
        false);

    public static IReadOnlyList<CollectionCase> All { get; } = [HashSet, Queue, Stack];
}
