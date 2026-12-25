using Xunit;

namespace LinqLite.Integration.Tests;

// Size-optimised: a Select of a value type the generator does not name runs after the Dispose of the walked
// collection, as System.Linq's does (LINQ-617).
public sealed class SizeOptLateSelectTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine(AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var on) && on);
        var rows = new Rows();
        Console.WriteLine(rows.Where(x => x > 0).Select(x => { Console.Write("s" + x); return new DateTime(x); })
            .Last().Ticks);
        Console.WriteLine(rows.Where(x => x > 0).Select(x => { Console.Write("s" + x); return (DayOfWeek)x; }).Last());
        Console.WriteLine(rows.Where(x => x > 9).Select(x => (DayOfWeek)x).LastOrDefault());

        sealed class Rows : ICollection<int>
        {
            public int Count => 2;
            public bool IsReadOnly => true;
            public IEnumerator<int> GetEnumerator() => new Walk();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            public void Add(int item) => throw new NotSupportedException();
            public void Clear() => throw new NotSupportedException();
            public bool Contains(int item) => false;
            public void CopyTo(int[] array, int arrayIndex) => throw new NotSupportedException();
            public bool Remove(int item) => false;

            private sealed class Walk : IEnumerator<int>
            {
                private int _at;
                public int Current => _at;
                object IEnumerator.Current => _at;
                public bool MoveNext() => ++_at <= 2;
                public void Reset() { }
                public void Dispose() => Console.Write("D");
            }
        }
        """;

    [Fact]
    public void ASelectOfAnUnnamedValueTypeRunsAfterTheDispose() => SizeOptHost.AssertSame(Program);
}
