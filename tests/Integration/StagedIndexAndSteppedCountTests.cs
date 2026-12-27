using Xunit;

namespace LinqLite.Integration.Tests;

// Two builds that failed (LINQ-611): an index from the end behind five cuts with a range, and a Take or Skip of a
// stepped walk over Range or Repeat in a generic method.
public sealed class StagedIndexAndSteppedCountTests
{
    private const string FromEnd = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var a = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
        var list = new List<int>(a);
        foreach (var k in new[] { -1, 0, 1, 2, 9 })
        {
            Row(() => a.Take(1..11).Take(1..9).Take(1..8).Take(1..7).Take(1..6).ElementAt(^k));
            Row(() => a.Take(^11..).Take(k..9).Take(1..8).Take(k..^1).Take(^6..).ElementAt(^k));
            Row(() => a.Take(^11..).Take(k..9).Take(1..8).Take(k..^1).Take(^6..).ElementAtOrDefault(^k));
            Row(() => a.Take(^11..).Take(k..9).Take(1..8).Take(k..^1).Take(^6..).ElementAt(k < 0 ? ^0 : k));
            Row(() => list.Take(^11..).Skip(1).Take(1..8).Skip(1).Take(1..6).Where(Say).ElementAt(^k));
            Row(() => Enumerable.Range(0, 30).Take(^11..).Take(k..9).Take(1..8).Take(k..^1).Take(1..6).ElementAt(^1));
        }

        static bool Say(int x) { Console.Write("." + x); return true; }
        static void Row(Func<int> run)
        {
            try { Console.WriteLine(run()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
        }
        """;

    private const string Stepped = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var n in new[] { -1, 0, 1, 3, 20 })
        {
            Console.WriteLine(Rep("x", n));
            Console.WriteLine(Twice("x", n));
            Console.WriteLine(Ran<int>(n));
            Console.WriteLine(Narrow("x", n));
            Console.WriteLine(Narrowed<int>(n));
            Console.WriteLine(Both<int>(n));
            Console.WriteLine(Fold("z", n));
        }
        var lazy = Lazy("q", 3);
        foreach (var x in lazy) Console.Write(x);
        foreach (var x in lazy) Console.Write(x);

        static string Rep<T>(T v, int n) =>
            Enumerable.Repeat(v, 9).Select(x => x).Where(x => Say(x)).Take(n).Aggregate("", (s, x) => s + x);
        static string Twice<T>(T v, int n) => Enumerable.Repeat(v, 9).Select(x => x).Where(x => Say(x))
            .Skip(n).Take(2).Skip(1).Aggregate("", (s, x) => s + x);
        static int Ran<T>(int n) => Enumerable.Range(0, 9).Select(x => x).Where(x => Say(x)).Skip(1).Take(n)
            .Aggregate(0, (s, x) => s * 10 + x);
        static string Narrow<T>(T v, int n) =>
            Enumerable.Repeat(v, 9).Take(n).Select(x => x).Where(x => Say(x)).Aggregate("", (s, x) => s + x);
        static int Narrowed<T>(int n) =>
            Enumerable.Range(0, 9).Skip(n).Select(x => x).Where(x => Say(x)).Aggregate(0, (s, x) => s * 10 + x);
        static int Both<T>(int n) => Enumerable.Range(0, 9).Take(6).Select(x => x).Where(x => Say(x)).Take(n)
            .Aggregate(0, (s, x) => s * 10 + x);
        static string Fold<T>(T v, int n) => Enumerable.Repeat(v, 9).Where(x => Say(x)).Select(x => x).Take(n)
            .Aggregate("", (s, x) => s + x, s => "<" + s + ">");
        static IEnumerable<T> Lazy<T>(T v, int n) =>
            Enumerable.Repeat(v, 9).Select(x => x).Where(x => Say(x)).Take(n);
        static bool Say<T>(T x) { Console.Write("." + x); return true; }
        """;

    [Fact]
    public void AnIndexFromTheEndBehindStagedRangesBuildsAndAnswers() =>
        Parity.Intercepted(FromEnd, left: ["Take.Take.Take.Take.Take.ElementAt LinkOutsideUnitTable"]);

    [Fact]
    public void ACountedSteppedWalkOverAGeneratedRootBuildsAndAnswers() => Parity.Intercepted(Stepped);
}
