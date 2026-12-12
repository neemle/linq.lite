using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(AllocationCollection.Name)]
public sealed class ToListPoolTests
{
    private const string ThrowingProgram = """
        using System;
        using System.Linq;

        int[] a = new int[1000];
        for (var i = 0; i < a.Length; i++) a[i] = i;
        for (var i = 0; i < 50; i++) Chain(a);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 2000; i++) Chain(a);
        Console.WriteLine((GC.GetAllocatedBytesForCurrentThread() - before) / 2000);

        static int Chain(int[] items)
        {
            try
            {
                var list = items.Where(x => x % 2 == 0).Select(x => Boom(x)).ToList();
                return list.Count;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static int Boom(int x) => x == 500 ? throw new InvalidOperationException("boom") : x;
        """;

    private const string RetentionProgram = """
        using System;
        using System.Linq;
        using System.Runtime.CompilerServices;

        var boxed = FillBoxed();
        var held = FillHolders();
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Console.WriteLine(boxed.Count(w => w.IsAlive) + " " + held.Count(w => w.IsAlive));

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference[] FillBoxed()
        {
            var items = new Boxed[3000];
            var weak = new WeakReference[items.Length];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = new Boxed(i);
                weak[i] = new WeakReference(items[i]);
            }
            var kept = items.Where(b => b.Value % 2 == 0).ToList();
            return weak;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference[] FillHolders()
        {
            var items = new Holder[3000];
            var weak = new WeakReference[items.Length];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = new Holder(i, new Boxed(i));
                weak[i] = new WeakReference(items[i].Reference);
            }
            var kept = items.Where(h => h.Value % 2 == 0).ToList();
            return weak;
        }

        sealed class Boxed(int value)
        {
            public int Value { get; } = value;
        }

        struct Holder(int value, Boxed reference)
        {
            public int Value { get; } = value;
            public Boxed Reference { get; } = reference;
        }
        """;

    [Fact]
    public void ThrowingLambdaReturnsTheRentedBufferSoTheBytesPerCallStayFarBelowTheBufferSize()
    {
        var generated = Harness.Run(ThrowingProgram);
        var on = long.Parse(generated.Output.Trim());

        TestContext.Current.TestOutputHelper?.WriteLine("throwing a.Where(p).Select(f).ToList() over 1000 elements, bytes per call with the generator on: " + on);
        Assert.NotEmpty(generated.GeneratedSources);
        Assert.True(on <= 4096, "generator on allocates " + on + " bytes per throwing call");
    }

    [Fact]
    public void ElementsDroppedAfterTheBufferedChainAreNotKeptAliveByThePool()
    {
        var classic = Harness.Classic(RetentionProgram);
        var generated = Harness.Run(RetentionProgram);

        Assert.NotEmpty(generated.GeneratedSources);
        Assert.Equal("0 0", classic.Output.Trim());
        Assert.Equal("0 0", generated.Output.Trim());
    }
}
