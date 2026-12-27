using Xunit;

namespace LinqLite.Integration.Tests;

// System.Linq counts a filtered list under Append, Prepend or Concat over the list's span: a predicate that writes
// to the list does not make it throw, in a generic method either (LINQ-633).
public sealed class GenericCountUnderAddedTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Row(() => Count(new List<int> { 1, 2, 3 }));
        Row(() => Appended(new List<int> { 1, 2, 3 }));
        Row(() => Prepended(new List<string> { "a" }));
        Row(() => Selected(new List<int> { 1, 2, 3 }));
        Row(() => Joined(new List<int> { 1, 2, 3 }, new[] { 4 }));
        Row(() => Before(new List<int> { 1, 2, 3 }));
        Row(() => Listed(new List<int> { 1, 2, 3 }));

        static void Row(Func<int> run)
        {
            try { Console.WriteLine(" " + run()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name); }
        }
        static bool Grow<T>(List<T> l, T x)
        {
            Console.Write(x);
            if (l.Count < 5) l.Add(x);
            return true;
        }
        static int Count<T>(List<T> l) => l.Where(x => Grow(l, x)).Count();
        static int Appended<T>(List<T> l) => l.Where(x => Grow(l, x)).Append(default!).Count();
        static int Prepended<T>(List<T> l) => l.Where(x => Grow(l, x)).Prepend(default!).Count();
        static int Selected<T>(List<T> l) => l.Where(x => Grow(l, x)).Select(x => x).Append(default!).Count();
        static int Joined<T>(List<T> l, T[] m) => l.Where(x => Grow(l, x)).Concat(m).Count();
        static int Before<T>(List<T> l) => l.Append(default!).Where(x => Grow(l, x)).Count();
        static int Listed<T>(List<T> l) => l.Where(x => Grow(l, x)).Append(default!).ToList().Count;
        """;

    [Fact]
    public void TheCountThrowsOnlyWhereSystemLinqsDoes() => Parity.Intercepted(
        Program, left: ["Append.Where.Count LinkOutsideUnitTable", "Where.Concat.Count LinkOutsideUnitTable"]);
}
