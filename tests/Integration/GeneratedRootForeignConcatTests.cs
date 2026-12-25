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

        foreach (var count in new[] { 1, 3, 9 })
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

    [Fact]
    public void AGeneratedRootJoinedToAnotherCollectionIsListedAsSystemLinqListsIt() =>
        ContinuedTerminalRun.Intercepted(Program, [.. Enumerable.Repeat("Concat.ToList", 6)]);
}
