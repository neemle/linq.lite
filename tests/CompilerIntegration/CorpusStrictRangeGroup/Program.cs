using System;
using System.Collections.Generic;
using System.Linq;

// A generator used as a method group is a bound LINQ operation as well: Strict must report it.
internal static class Program
{
    static void Main()
    {
        Func<int, int, IEnumerable<int>> make = Enumerable.Range;
        Console.WriteLine("group:" + string.Join(",", make(1, 3)));
    }
}
