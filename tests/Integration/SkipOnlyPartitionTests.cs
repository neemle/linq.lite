using System.Text;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// A partition that only skips keeps no upper bound, so nothing generated may read one: every kind of link and every
// root before a Skip, then First, FirstOrDefault, Any and ElementAt.
public sealed class SkipOnlyPartitionTests
{
    private const string Head = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Collections.Immutable;
        using System.Linq;

        int[] a = [3, 1, 4, 1, 5, 2];
        int[] more = [2, 3, 7];
        var list = new List<int>(a);
        var set = new HashSet<int>(a);
        var sorted = new SortedSet<int>(a);
        var queue = new Queue<int>(a);
        var stack = new Stack<int>(a);
        var linked = new LinkedList<int>(a);
        var dictionary = a.Distinct().ToDictionary(x => x);
        var text = string.Concat("3141", "52");
        var immutable = ImmutableArray.Create(a);
        var frozen = ImmutableList.Create(a);
        var unordered = ImmutableHashSet.Create(a);
        var segment = new ArraySegment<int>(a, 1, 4);
        var boxed = new System.Collections.ObjectModel.Collection<int>(list);
        var derived = new Mine { 3, 1, 4, 1, 5 };
        var open = new Open(a);
        var value = new Value(a);
        IEnumerable<int> sequence = a;
        IReadOnlyList<int> readOnly = list;
        ICollection<int> collection = list;
        var grid = new int[,] { { 3, 1 }, { 4, 1 } };
        var log = new System.Text.StringBuilder();
        Func<int, bool> p = x => { log.Append('p').Append(x); return x > 1; };
        Func<int, bool> q = x => { log.Append('q').Append(x); return x > 2; };
        Func<int, int> f = x => { log.Append('f').Append(x); return x % 4; };

        string Show(object? item) => item is IEnumerable items && item is not string
            ? "[" + string.Join(",", items.Cast<object>()) + "]"
            : item + "";

        void Run(string name, Func<int, int, int, string> go)
        {
            var written = new System.Text.StringBuilder(name);
            foreach (var m in new[] { 0, 2, 9 })
            foreach (var n in new[] { -1, 0, 1, 3, 9 })
            foreach (var i in new[] { 0, 1 })
            {
                log.Clear();
                string outcome;
                try { outcome = go(m, n, i); }
                catch (Exception e) { outcome = e.GetType().Name + (e as ArgumentException)?.ParamName; }
                written.Append(' ').Append(outcome).Append(':').Append(log);
            }

            Console.WriteLine(written);
        }

        """;

    private const string Types = """

        class Mine : List<int>;

        class Open(params int[] values) : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)values).GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        readonly struct Value(int[] values) : IReadOnlyCollection<int>
        {
            public int Count => values.Length;

            public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)values).GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        """;

    private static readonly string[] Links =
    [
        "Where(p)", "Where((x, at) => at > 0)", "Select(f)", "Select((x, at) => x + at)", "TakeWhile(q)",
        "TakeWhile((x, at) => at < 3)", "SkipWhile(q)", "SkipWhile((x, at) => at < 1)", "SkipLast(1)",
        "TakeLast(3)", "Index()", "DefaultIfEmpty()", "DefaultIfEmpty(5)", "Cast<int>()", "OfType<int>()",
        "Where(x => true).Reverse()", "Distinct()", "Distinct(EqualityComparer<int>.Default)", "DistinctBy(f)", "Chunk(2)",
        "Zip(more)", "Zip(more, (x, y) => x + y)", "Zip(more, more)", "SelectMany(x => new[] { x, x })",
        "SelectMany((x, at) => new[] { x, at })", "SelectMany(x => new[] { x }, (x, y) => x + y)", "Order()",
        "OrderDescending()", "OrderBy(f)", "OrderByDescending(f)", "OrderBy(f).ThenBy(x => x)", "Union(more)",
        "UnionBy(more, f)", "Except(more)", "ExceptBy(more, f)", "Intersect(more)", "IntersectBy(more, f)",
        "GroupBy(f)", "GroupBy(f, x => x)", "GroupBy(f, (key, items) => key)", "Join(more, f, f, (x, y) => x + y)",
        "GroupJoin(more, f, f, (x, items) => x)", "LeftJoin(more, f, f, (x, y) => x + y)",
        "RightJoin(more, f, f, (x, y) => x + y)", "Append(9)", "Prepend(9)", "Concat(more)", "Take(1..4)",
        "Where(p).Distinct()", "Select(f).Distinct()", "Distinct().Where(p)", "Distinct().Select(f)",
    ];

    private static readonly string[] Roots =
    [
        "a", "list", "set", "sorted", "queue", "stack", "linked", "dictionary.Keys", "dictionary.Values",
        "dictionary.Select(pair => pair.Key)", "text.Select(c => c - '0')", "immutable", "frozen", "unordered",
        "segment", "boxed", "derived", "open", "value", "sequence", "readOnly", "collection",
        "Enumerable.Range(1, 6)", "Enumerable.Repeat(3, 4)", "grid.Cast<int>()", "grid.OfType<int>()",
    ];

    private static readonly string[] Terminals =
        ["First()", "FirstOrDefault()", "Any()", "ElementAt(i)", "ElementAtOrDefault(i)"];

    [Theory]
    [InlineData(OptimizationLevel.Debug)]
    [InlineData(OptimizationLevel.Release)]
    public void EveryLinkBeforeASkipAnswersAsSystemLinqDoes(OptimizationLevel level) => Check(
        level,
        (from root in new[] { "a", "list" }
         from link in Links
         from terminal in Terminals
         select $"{root}.{link}.Skip(n).{terminal}")
        .Concat(
            from link in Links
            from cut in new[] { "Skip(n).Skip(i)", "Take(m).Skip(n)", "Skip(n).Take(m)", "Skip(n).Select(x => x)" }
            from terminal in new[] { "FirstOrDefault()", "Any()" }
            select $"a.{link}.{cut}.{terminal}"));

    [Fact]
    public void EveryRootBeforeASkipAnswersAsSystemLinqDoes() => Check(
        OptimizationLevel.Debug,
        from root in Roots
        from link in new[]
        {
            "", ".Where(p)", ".Select(f)", ".Distinct()", ".SkipWhile(q)", ".Except(more)", ".Append(9)",
            ".Concat(more)",
        }
        from terminal in Terminals
        select $"{root}{link}.Skip(n).{terminal}");

    private static void Check(OptimizationLevel level, IEnumerable<string> chains)
    {
        var source = new StringBuilder(Head);
        foreach (var chain in chains)
        {
            source.Append("Run(\"").Append(chain.Replace("'", "", StringComparison.Ordinal))
                .Append("\", (m, n, i) => Show(").Append(chain).Append("));\n");
        }

        var program = source.Append(Types).ToString();
        var generated = Harness.Run(program, level);

        Assert.Empty(generated.Diagnostics);
        Parity.AssertSame(Harness.Classic(program), generated);
        Assert.True(Parity.InterceptorCount(generated) > 500);
    }
}
