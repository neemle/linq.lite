using System.Runtime.CompilerServices;
using System.Text;

// Investigation only (LINQ-303): the idle-window reproducer of the background collection, runnable in NativeAOT
// (counters only, no listener). Each round allocates one large array, so the next collections are generation 2
// ones (background ones when concurrent GC is on); the thread then holds an unused part of its allocation context
// and reads its allocated bytes around a call that allocates nothing.
static class IdleProbe
{
    static byte[]? Large;
    static object? Small;

    public static int Run(int rounds, int calls)
    {
        Diagnostics.Mode();
        var random = new Random(7);
        var deltas = new List<long>();
        var window = new long[calls];
        var gc2 = GC.CollectionCount(2);
        for (var round = 0; round < rounds; round++)
        {
            Large = new byte[80_000_000];
            Window(window, random.Next(1, 300));
            if (round > 0) foreach (var delta in window) if (delta != 0) deltas.Add(delta);
        }
        deltas.Sort();
        var text = new StringBuilder();
        foreach (var delta in deltas) text.Append(delta).Append(' ');
        Console.Error.WriteLine($"idle rounds={rounds} calls={calls} extraReadings={deltas.Count} gen2Collections={GC.CollectionCount(2) - gc2} values {text}");
        return 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static long Spin(long x) => (x * 31) ^ (x >> 3);

    static void Window(long[] deltas, int objects)
    {
        for (var k = 0; k < objects; k++) Small = new object();
        long sink = 0;
        for (var i = 0; i < deltas.Length; i++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            sink += Spin(i);
            deltas[i] = GC.GetAllocatedBytesForCurrentThread() - before;
        }
        GC.KeepAlive(sink);
    }
}
