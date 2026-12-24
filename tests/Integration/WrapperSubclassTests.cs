using Xunit;

namespace LinqLite.Integration.Tests;

// A wrapper over a window of a List<T> subclass reads the subclass as System.Linq reads it, call for call.
public sealed class WrapperSubclassTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var list in new List<int>[] { new() { 1, 2, 3 }, new Own { 1, 2, 3 }, new Own { Shrinks = 3 } })
        {
            list.AddRange(list.Count == 0 ? new[] { 1, 2, 3 } : Array.Empty<int>());

            Row(() => list.Skip(1).Prepend(7).ElementAt(1));
            Row(() => list.Skip(1).Prepend(7).ElementAt(2));
            Row(() => list.Skip(1).Prepend(7).ElementAtOrDefault(1));
            Row(() => list.Skip(1).Prepend(7).ElementAtOrDefault(9));
            Row(() => list.Skip(1).Prepend(7).Select(x => x * 2).ElementAt(1));
            Row(() => list.Skip(1).Append(7).Append(8).Last());
            Row(() => list.Skip(1).Append(7).Append(8).LastOrDefault());
            Row(() => list.Take(2).Prepend(1).Append(2).Last());
        }

        static void Row(Func<int> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name); }
        }

        sealed class Own : List<int>, IList<int>
        {
            private int _asked;

            public int Shrinks { get; init; }

            int ICollection<int>.Count
            {
                get
                {
                    Console.Write("count ");
                    return ++_asked == Shrinks ? 0 : Count;
                }
            }

            int IList<int>.this[int index]
            {
                get
                {
                    Console.Write("at" + index + " ");
                    return this[index];
                }
                set => this[index] = value;
            }
        }
        """;

    [Fact]
    public void TheCountAndTheIndexerOfASubclassAreAskedAsOftenAsSystemLinqAsksThem() => Parity.Intercepted(Program);
}
