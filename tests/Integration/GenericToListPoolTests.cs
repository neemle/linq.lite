using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericToListPoolTests
{
    private const string RetentionProgram = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        Fill();
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Console.WriteLine(Boxed.Weak.Count(w => w.IsAlive));

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Fill()
        {
            var items = new int[3000];
            for (var i = 0; i < items.Length; i++) items[i] = i;
            var kept = G.Kept(items, x => x % 2 == 0, x => new Boxed(x));
            var again = G.Chained(items, x => x % 2 == 1, x => x + 1, x => new Boxed(x));
        }

        static class G
        {
            public static List<U> Kept<T, U>(T[] a, Func<T, bool> p, Func<T, U> f) => a.Where(p).Select(f).ToList();

            public static List<V> Chained<T, U, V>(T[] a, Func<T, bool> p, Func<T, U> f, Func<U, V> g)
                => a.Where(p).Select(f).Select(g).ToList();
        }

        sealed class Boxed
        {
            public static readonly List<WeakReference> Weak = new();

            public Boxed(int value)
            {
                Value = value;
                Weak.Add(new WeakReference(this));
            }

            public int Value { get; }
        }
        """;

    [Fact]
    public void ElementsOfAnotherTypeDroppedAfterABufferedGenericChainAreNotKeptAliveByThePool()
    {
        var classic = Harness.Classic(RetentionProgram);
        var generated = Harness.Run(RetentionProgram);

        Assert.NotEmpty(generated.GeneratedSources);
        Assert.Equal("0", classic.Output.Trim());
        Assert.Equal("0", generated.Output.Trim());
    }
}
