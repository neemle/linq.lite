using System;
using System.Linq;

internal static class Program
{
    static void Main()
    {
        int[] numbers = { 1, 11, 51, 101 };
        int[] empty = Array.Empty<int>();
        string[] words = { "one", null, "two" };
        Console.WriteLine("chain:" + numbers.Where(x => x > 10).Select(x => x * 2).Any(x => x > 100));
        Console.WriteLine("site1:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site2:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site3:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site4:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site5:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site6:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site7:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site8:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site9:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site10:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site11:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site12:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site13:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site14:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site15:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site16:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site17:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site18:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site19:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site20:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site21:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site22:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site23:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site24:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site25:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site26:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site27:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site28:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site29:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("site30:" + numbers.Any() + ":" + numbers.Count());
        Console.WriteLine("empty:" + empty.Any() + ":" + empty.Count());
        Console.WriteLine("strings:" + words.Any() + ":" + words.Count());
        // Warm both JIT and cached delegates before measuring the same hot chain.
        for (int i = 0; i < 1000; i++) Probe(numbers);
        long before = GC.GetAllocatedBytesForCurrentThread();
        int total = 0;
        for (int i = 0; i < 10000; i++) if (Probe(numbers)) total++;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine("probe-result:" + total);
        Console.WriteLine("allocation:" + allocated);
    }
    static bool Probe(int[] numbers) => numbers.Any() && numbers.Count() > 0 && numbers.Where(x => x > 10).Select(x => x * 2).Any(x => x > 100);
}
