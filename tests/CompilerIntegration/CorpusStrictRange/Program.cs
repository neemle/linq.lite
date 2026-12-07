using System;
using System.Collections.Generic;
using System.Linq;

// Generation is LINQ too (FR-013): Strict must report a bound Enumerable.Range, Repeat or Empty call even though the planner treats generators as sources.
internal static class Program
{
    static void Main()
    {
        foreach (var value in Enumerable.Range(1, 3)) Console.WriteLine("range:" + value);
        Console.WriteLine("repeat:" + string.Join(",", Enumerable.Repeat(7, 2)));
        Console.WriteLine("empty:" + Enumerable.Empty<int>().Count());
    }
}
