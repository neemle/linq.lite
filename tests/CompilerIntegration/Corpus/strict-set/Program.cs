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
        Console.WriteLine("strict-todictionary:" + values.ToDictionary(x => x, x => x * 2).Count);
        System.Collections.Generic.IEqualityComparer<int> strictComparer = System.Collections.Generic.EqualityComparer<int>.Default;
        Console.WriteLine("strict-todictionary-list:" + new System.Collections.Generic.List<int>(values).ToDictionary(x => x, strictComparer).Count);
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
