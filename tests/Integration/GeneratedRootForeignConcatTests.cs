using System.Linq;
using Xunit;

namespace LinqLite.Integration.Tests;

// ToList of a Range or Repeat joined to another collection compiles and fills and sizes as System.Linq does.
public sealed class GeneratedRootForeignConcatTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        static void Show<T>(List<T> list) => Console.WriteLine(list.Capacity + "[" + string.Join(";", list) + "]");

        static IEnumerable<int> Lazy(int count)
        {
            for (var value = 0; value < count; value++) yield return value;
        }

        foreach (var count in new[] { 0, 1, 3, 9 })
        {
            var set = new HashSet<int> { 1, 2 };
            var queue = new Queue<int>(Lazy(count));
            Show(Enumerable.Range(0, count).Concat(set).ToList());
            Show(Enumerable.Range(0, count).Concat(queue).ToList());
            Show(Enumerable.Range(0, count).Concat(new Mine()).ToList());
            Show(Enumerable.Range(0, count).Concat(Lazy(7)).ToList());
            Show(Enumerable.Repeat(7, count).Concat(set).ToList());
            Show(Enumerable.Repeat("a", count).Concat(new Queue<string>(new[] { "b", "c" })).ToList());
        }

        class Mine : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator()
            {
                yield return 4;
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }
        """;

    private const string Others = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        static void Show<T>(List<T> list) => Console.WriteLine(list.Capacity + "[" + string.Join(";", list) + "]");

        foreach (var held in new[] { new int[0], new[] { 5, 3, 5, 1 } })
        {
            var stack = new Stack<int>(held);
            var sorted = new SortedSet<int>(held);
            var linked = new LinkedList<int>(held);
            var map = new Dictionary<int, int>();
            foreach (var key in held) map[key] = -key;
            IEnumerable<int> sequence = new HashSet<int>(held);
            foreach (var count in new[] { 0, 2 })
            {
                Show(Enumerable.Range(3, count).Concat(stack).ToList());
                Show(Enumerable.Range(3, count).Concat(sorted).ToList());
                Show(Enumerable.Range(3, count).Concat(linked).ToList());
                Show(Enumerable.Range(3, count).Concat(map.Keys).ToList());
                Show(Enumerable.Range(3, count).Concat(map.Values).ToList());
                Show(Enumerable.Range(3, count).Concat(sequence).ToList());
                Show(Enumerable.Repeat(7, count).Concat(stack).ToList());
                Show(Enumerable.Repeat(7, count).Concat(sorted).ToList());
                Show(Enumerable.Repeat(7, count).Concat(linked).ToList());
                Show(Enumerable.Repeat(7, count).Concat(map.Keys).ToList());
                Show(Enumerable.Repeat(7, count).Concat(map.Values).ToList());
                Show(Enumerable.Repeat(7, count).Concat(sequence).ToList());
            }
        }
        """;

    [Fact]
    public void AGeneratedRootJoinedToAnotherCollectionIsListedAsSystemLinqListsIt() =>
        ContinuedTerminalRun.Intercepted(Program, [.. Enumerable.Repeat("Concat.ToList", 6)]);

    [Fact]
    public void AGeneratedRootOfNoElementJoinedToEachOtherKindOfCollectionIsListedAsSystemLinqListsIt() =>
        ContinuedTerminalRun.Intercepted(Others, [.. Enumerable.Repeat("Concat.ToList", 12)]);
}
