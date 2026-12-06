using System;
using System.Linq;
internal static partial class Program
{
    static partial void Extra();
    static void Main()
    {
        int[] values = { 1, 11, 51, 101 };
        Console.WriteLine("strict-any:" + values.Any());
        Console.WriteLine("strict-count:" + values.Count());
        Extra();
        for (int i = 0; i < 1000; i++) Probe(values);
        long before = GC.GetAllocatedBytesForCurrentThread();
        int total = 0;
        for (int i = 0; i < 10000; i++) if (Probe(values)) total++;
        Console.WriteLine("probe-result:" + total);
        Console.WriteLine("allocation:" + (GC.GetAllocatedBytesForCurrentThread() - before));
    }
    static bool Probe(int[] values) => values.Where(x => x > 10).Select(x => x * 2).Any(x => x > 100);
}
