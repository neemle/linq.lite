using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericToListPoolTests
{
    private const string RetentionProgram = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        var held = Fill();
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Console.WriteLine(held.Count(w => w.IsAlive));

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference[] Fill()
        {
            var items = new Boxed[3000];
            var weak = new WeakReference[items.Length];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = new Boxed(i);
                weak[i] = new WeakReference(items[i]);
            }
            var kept = G.Kept(items, b => b.Value % 2 == 0, b => b);
            return weak;
        }

        static class G
        {
            public static List<U> Kept<T, U>(T[] a, Func<T, bool> p, Func<T, U> f) => a.Where(p).Select(f).ToList();
        }

        sealed class Boxed(int value)
        {
            public int Value { get; } = value;
        }
        """;

    [Fact]
    public void ElementsDroppedAfterABufferedGenericChainAreNotKeptAliveByThePool()
    {
        var classic = Harness.Classic(RetentionProgram);
        var generated = Harness.Run(RetentionProgram);

        Assert.NotEmpty(generated.GeneratedSources);
        Assert.Equal("0", classic.Output.Trim());
        Assert.Equal("0", generated.Output.Trim());
    }
}
