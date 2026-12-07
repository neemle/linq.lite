using System;
using System.Collections.Generic;
using System.Linq;

// A project may define its own System.Linq.Enumerable. Calls that bind to it are the project's code, not framework LINQ: they must never be rewritten.
// The operator has the shape of the framework one (generic, IEnumerable<T> first) and the more specific key type, so it wins overload resolution.
namespace System.Linq
{
    internal static class Enumerable
    {
        public static int MinBy<T>(this IEnumerable<T> source, Func<T, int> keySelector) => 7;
    }
}

internal static class Program
{
    static void Main()
    {
        int[] values = { 5, 3, 9 };
        Console.WriteLine("minby:" + values.MinBy(x => x));
        Console.WriteLine("explicit:" + System.Linq.Enumerable.MinBy(values, x => -x));
    }
}
