using Xunit;

namespace LinqLite.Integration.Tests;

// A consumer under the size-optimised System.Linq, generator off and on: its sources tell when and how they are read.
public sealed class CompactRootTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Collections.ObjectModel;
        using System.Linq;

        Console.WriteLine("size-optimised " + (AppContext.TryGetSwitch(
            "System.Linq.Enumerable.IsSizeOptimized", out var on) && on));

        var last = new Rows();
        Console.WriteLine(last.Where(x => true).Select(x => last.Closed ? x : -1).Last());
        var lastOr = new Rows();
        Console.WriteLine(lastOr.Where(x => true).Select(x => lastOr.Closed ? x : -1).LastOrDefault());

        var snapshot = new Snapshot { 1, 2, 3 };
        Console.WriteLine(snapshot.Select(x =>
        {
            if (x == 1)
            {
                snapshot.Clear();
            }

            return x;
        }).Count());

        IList<int> reversed = new Reversed { 1, 2, 3 };
        Console.WriteLine(reversed.Select(x => x).First());

        var picked = new Logged { 7 };
        Console.WriteLine(picked.Select(x => x).First() + " " + picked.Closed);
        var kept = new Logged { 7 };
        Console.WriteLine(kept.Where(x => true).First() + " " + kept.Closed);
        var summed = new Logged { 7 };
        Console.WriteLine(summed.Select(x => x).Sum() + " " + summed.Closed);

        IList<int[][,]> deep = new List<int[][,]> { new int[2][,] };
        Console.WriteLine(deep.Select(x => x.Length).First());
        IList<int[]?[,]> marked = new List<int[]?[,]> { new int[1, 3][] };
        Console.WriteLine(marked.Select(x => x.Length).First());

        unsafe
        {
            var map = new Dictionary<string, int*[]>();
            Console.WriteLine(map.Keys.Where(k => true).Count());
            var cells = new int*[0, 0];
            Console.WriteLine(cells.Cast<object>().Where(x => true).Count());
        }

        sealed class Rows : IEnumerable<int>, IEnumerator<int>
        {
            private int at;

            public bool Closed;

            public int Current => at;

            object IEnumerator.Current => at;

            public bool MoveNext() => ++at <= 3;

            public IEnumerator<int> GetEnumerator() => this;

            IEnumerator IEnumerable.GetEnumerator() => this;

            public void Reset() => throw new NotSupportedException();

            public void Dispose() => Closed = true;
        }

        sealed class Snapshot : Collection<int>, IEnumerable<int>
        {
            IEnumerator<int> IEnumerable<int>.GetEnumerator() => new List<int>(Items).GetEnumerator();
        }

        sealed class Reversed : List<int>, IEnumerable<int>
        {
            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                for (var at = Count - 1; at >= 0; at--)
                {
                    yield return this[at];
                }
            }
        }

        sealed class Logged : Collection<int>, IEnumerable<int>
        {
            public bool Closed;

            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                try
                {
                    yield return 7;
                }
                finally
                {
                    Closed = true;
                }
            }
        }
        """;

    [Fact]
    public void ItCompilesAndAnswersAsSystemLinqDoes()
    {
        var on = OffAndOn.Run(
            Program, "-p:UseSizeOptimizedLinq=true", "-p:AllowUnsafeBlocks=true", "-p:LinqLiteQueryRewrite=false");

        Assert.NotEmpty(on.GeneratedFiles);
        Assert.StartsWith("size-optimised True", on.Output, StringComparison.Ordinal);
    }
}
