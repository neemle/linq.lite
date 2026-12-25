using Xunit;

namespace LinqLite.Integration.Tests;

// Behind a head that is an empty array System.Linq hands the last operand of Concat on, and Last with a predicate
// searches it from the end (LINQ-641).
public sealed class LastOverEmptiedHeadTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = [], b = [], tail = [1, 2, 3], full = [4, 5];
        var list = new List<int> { 1, 2, 3 };
        foreach (var root in new[] { a, full })
        {
            Row(() => root.Concat(b).Where(x => x > 9).Concat(tail).Last(Say));
            Row(() => root.Concat(b).Where(x => x > 9).Concat(tail).LastOrDefault(Say));
            Row(() => root.Concat(b).Where(x => x > 9).Concat(tail).LastOrDefault(Say, 7));
            Row(() => root.Concat(b).Where(x => x > 9).Concat(list).Last(Say));
            Row(() => root.Concat(b).Select(x => x).Concat(tail).Last(Say));
            Row(() => root.Concat(b).Where(x => x > 9).Concat(a).Concat(tail).Last(Say));
            Row(() => root.Concat(b).Where(x => x > 9).Concat(tail).Concat(b).Last(Say));
            Row(() => root.Concat(b).Where(x => x > 9).Concat(a).Last(Say));
        }

        static bool Say(int x) { Console.Write(x); return true; }
        static void Row(Func<int> run)
        {
            try { Console.WriteLine(" " + run()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name); }
        }
        """;

    [Fact]
    public void LastWithAPredicateAsksInTheOrderOfSystemLinq() => Parity.Intercepted(Program);
}
