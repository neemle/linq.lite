using Xunit;

namespace LinqLite.Integration.Tests;

// A selector armed to throw on every element outside the window, and on every element of an empty or collapsed one:
// no terminal reaches it, so nothing throws and nothing is read that System.Linq does not read.
public sealed class SelectWindowTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3, 4, 5 };
        List<int> list = new(array);

        T.Run(() => array.Select(x => T.Inside(x)).Skip(2).Take(2).Count());
        T.Run(() => array.Select(x => T.Inside(x)).Skip(2).Take(2).Sum());
        T.Run(() => array.Select(x => T.Inside(x)).Skip(2).Take(2).Max());
        T.Run(() => array.Select(x => T.Inside(x)).Skip(2).Take(2).First());
        T.Run(() => array.Select(x => T.Inside(x)).Skip(2).Take(2).Last());
        T.Run(() => array.Select(x => T.Inside(x)).Skip(2).Take(2).ElementAt(1));
        T.Run(() => array.Select(x => T.Inside(x)).Skip(2).Take(2).Contains(40));
        T.Run(() => array.Select(x => T.Inside(x)).Skip(2).Take(2).Contains(50));
        T.Run(() => array.Select(x => T.Inside(x)).Skip(2).Take(2).LastOrDefault(x => x > 0));
        T.Run(() => string.Join(",", array.Select(x => T.Inside(x)).Skip(2).Take(2).ToArray()));
        T.Run(() => string.Join(",", array.Skip(2).Take(2).Select(x => T.Inside(x)).ToList()));
        T.Run(() => list.Select(x => T.Inside(x)).Skip(2).Take(2).Count());
        T.Run(() => list.Select(x => T.Inside(x)).Take(4).Skip(2).Sum());
        T.Run(() => list.Skip(2).Select(x => T.Inside(x)).Take(2).Min());
        T.Run(() => list.Select(x => T.Inside(x)).Skip(2).Take(2).Contains(50));
        T.Run(() => string.Join(",", list.Select(x => T.Inside(x)).Skip(2).Take(2).ToList()));
        T.Run(() => string.Join(",", list.Skip(2).Take(2).Select(x => T.Inside(x)).ToArray()));

        T.Run(() => array.Select(x => T.Never(x)).Skip(5).Count());
        T.Run(() => array.Select(x => T.Never(x)).Take(2).Skip(2).Sum());
        T.Run(() => array.Select(x => T.Never(x)).Take(0).FirstOrDefault());
        T.Run(() => array.Select(x => T.Never(x)).Skip(9).First());
        T.Run(() => array.Select(x => T.Never(x)).Take(9).Skip(9).ElementAt(0));
        T.Run(() => array.Skip(9).Select(x => T.Never(x)).Count());
        T.Run(() => list.Select(x => T.Never(x)).Skip(9).Count());
        T.Run(() => list.Select(x => T.Never(x)).Skip(9).Contains(1));
        T.Run(() => string.Join(",", list.Select(x => T.Never(x)).Skip(9).ToArray()));
        T.Run(() => string.Join(",", list.Skip(9).Take(2).Select(x => T.Never(x)).ToList()));
        T.Run(() => list.Select(x => T.Never(x)).Skip(9).Last());

        // Contains asks the default comparer about each selected value of the window, the selected one first.
        T.Run(() => array.Select(x => new Recorded(x)).Skip(1).Take(3).Contains(new Recorded(3)));
        T.Run(() => list.Skip(1).Select(x => new Recorded(x)).Contains(new Recorded(9)));

        // Sum overflows at the element System.Linq overflows at, and runs no selector after it.
        T.Run(() => array.Select(x => T.Huge(x)).Skip(1).Sum());
        T.Run(() => list.Skip(1).Select(x => T.Huge(x)).Take(3).Sum());

        class Recorded(int value)
        {
            private readonly int held = value;

            public override bool Equals(object? other)
            {
                Console.Write("e" + held + ":" + ((Recorded)other!).held + " ");
                return held == ((Recorded)other).held;
            }

            public override int GetHashCode() => held;
        }

        static class T
        {
            public static int Inside(int x)
            {
                Console.Write("s" + x + " ");
                return x is 3 or 4 ? x * 10 : throw new NotSupportedException("outside " + x);
            }

            public static int Never(int x) => throw new NotSupportedException("empty " + x);

            public static int Huge(int x)
            {
                Console.Write("h" + x + " ");
                return int.MaxValue - 1;
            }

            public static void Run<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }
        }
        """;

    // A list whose interface Count is not its own: every window reads that Count, and the reference's subtractions
    // wrap, each in its own way for the index, the ends, the count and the walk.
    private const string Miscounted = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var reported in new[] { int.MinValue, int.MinValue + 1, -1, 0, 1, 2, 5, int.MaxValue })
        {
            foreach (var skip in new[] { 1, 4, int.MaxValue })
            {
                var odd = new Odd { 1, 2, 3 };
                odd.Reported = reported;
                List<int> list = odd;
                T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).Count());
                T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).Any());
                T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).First());
                T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).Last());
                T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).Sum());
                T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).Contains(30));
                T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).Single());
                T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).LastOrDefault(x => x > 0));
                T.Run(() => string.Join(",", list.Select(x => T.Seen(x)).Skip(skip).Take(4).ToArray()));
                T.Run(() => string.Join(",", list.Skip(skip).Take(4).Select(x => T.Seen(x)).ToList()));
                T.Run(() => list.Skip(skip).Take(4).Count());
                T.Run(() => list.Skip(skip).Take(4).Sum());
                foreach (var index in new[] { -1, 0, 1, 2, int.MaxValue })
                {
                    T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).ElementAtOrDefault(index));
                    T.Run(() => list.Select(x => T.Seen(x)).Skip(skip).Take(4).ElementAt(index));
                    T.Run(() => list.Skip(skip).Take(4).ElementAtOrDefault(index));
                    T.Run(() => list.Select(x => T.Seen(x)).Skip(0).ElementAtOrDefault(index));
                }
            }
        }

        class Odd : List<int>, ICollection<int>
        {
            public int Reported { get; set; }

            int ICollection<int>.Count => Reported;
        }

        static class T
        {
            public static int Seen(int x)
            {
                Console.Write("s" + x + " ");
                return x * 10;
            }

            public static void Run<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }
        }
        """;

    // Every Count and indexer read through IList<T> is written beside the selector calls, and the Count of Falling is
    // 0 after its first answer.
    private const string Calls = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Text;

        foreach (var skip in new[] { -1, 0, 1, 3, 9 })
        {
            foreach (var take in new[] { 1, 2, 9 })
            {
                Both(() => new Traced { 1, 2, 3, 4 }, skip, take);
                Both(() => new Falling { 1, 2, 3, 4 }, skip, take);
            }
        }

        static void Both(Func<List<int>> make, int skip, int take)
        {
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).Count());
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).Any());
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).First());
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).Last());
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).Single());
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).SingleOrDefault());
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).ElementAt(-1));
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).ElementAt(1));
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).ElementAtOrDefault(0));
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).ElementAtOrDefault(4));
            T.Write(() => make().Select(x => T.Seen(x)).Skip(skip).Take(take).Contains(20));
            T.Write(() => string.Join(",", make().Select(x => T.Seen(x)).Skip(skip).Take(take).ToArray()));
            T.Write(() => string.Join(",", make().Skip(skip).Take(take).Select(x => T.Seen(x)).ToList()));
            T.Write(() => make().Skip(skip).Take(take).Select(x => T.Seen(x)).Sum());
            T.Write(() => make().Skip(skip).Take(take).Select(x => T.Seen(x)).Last(x => x > 0));
        }

        class Traced : List<int>, IList<int>
        {
            int ICollection<int>.Count => Answer();

            int IList<int>.this[int index]
            {
                get
                {
                    T.Trace.Append(" i").Append(index);
                    return base[index];
                }

                set => throw new NotSupportedException();
            }

            protected virtual int Answer()
            {
                T.Trace.Append(" C");
                return base.Count;
            }
        }

        class Falling : Traced
        {
            private bool answered;

            protected override int Answer()
            {
                var held = base.Answer();
                var first = !answered;
                answered = true;
                return first ? held : 0;
            }
        }

        static class T
        {
            public static readonly StringBuilder Trace = new();

            public static int Seen(int x)
            {
                Trace.Append(" s").Append(x);
                return x * 10;
            }

            public static void Write<R>(Func<R> go)
            {
                Trace.Clear();
                string outcome;
                try { outcome = "= " + go(); }
                catch (Exception e) { outcome = "! " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName; }
                Console.WriteLine(outcome + Trace);
            }
        }
        """;

    // The capacity of the default System.Linq; the size-optimised one of NativeAOT grows its list instead.
    private const string Sized = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = Enumerable.Range(0, 100).ToArray();
        List<int> list = new(array);

        foreach (var (skip, take) in new[] { (-1, 200), (0, 5), (2, 5), (10, 80), (95, 9), (200, 1) })
        {
            Console.WriteLine(array.Select(x => x + 1).Skip(skip).Take(take).ToList().Capacity);
            Console.WriteLine(array.Skip(skip).Take(take).Select(x => x + 1).ToList().Capacity);
            Console.WriteLine(list.Select(x => x + 1).Skip(skip).Take(take).ToList().Capacity);
            Console.WriteLine(list.Skip(skip).Take(take).Select(x => x + 1).ToList().Capacity);
            Console.WriteLine(list.Select(x => x + 1).Skip(skip).ToList().Capacity);
        }
        """;

    // ToArray and ToList fill by one loop: whole sources and windows, several selectors, generic and changed roots.
    private const string Copies = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 1, 2, 3, 4, 5 };
        object[] covariant = new string[] { "a", "b", "c" };
        List<int> list = new(array);

        T.Write(() => array.Select(x => T.Trace("s", x)).Select(x => T.Trace("t", x * 2)).ToArray());
        T.Write(() => array.Select(x => T.Trace("s", x)).Select(x => T.Trace("t", x * 2)).ToList());
        T.Write(() => array.Select(x => T.Trace("s", x)).Skip(1).Select(x => T.Trace("t", x * 2)).Take(3).ToArray());
        T.Write(() => list.Select(x => T.Trace("s", x)).Select(x => T.Trace("t", x * 2)).ToArray());
        T.Write(() => list.Skip(1).Select(x => T.Trace("s", x)).Select(x => T.Trace("t", x * 2)).ToList());
        T.Write(() => list.Select(x => T.Trace("s", x)).Skip(-1).ToList());
        T.Write(() => covariant.Select(x => x + "!").ToArray());
        T.Write(() => covariant.Skip(1).Select(x => x + "!").ToList());
        T.Generic(array, x => "n" + x);
        T.Generic(new[] { "p", "qq", "rrr" }, x => x.Length);

        T.Write(() => array.Select(x => array[x % 5] = x + 10).ToArray());
        T.Write(() => list.Select(x => list[x % 5] = x + 10).ToList());
        T.Write(() => list.Select(x => list[x % 5] = x + 10).Skip(1).ToArray());
        T.Write(() => list.Select(x => { list.RemoveAt(list.Count - 1); return x; }).ToList());
        T.Write(() => list.Select(x => { list.Add(x); return x; }).Skip(1).ToList());
        T.Write(() => list.Select(x => { list.RemoveAt(0); return x; }).Skip(1).ToList());

        static class T
        {
            private static string trace = "";

            public static int Trace(string at, int x)
            {
                trace += " " + at + x;
                return x;
            }

            public static void Write<R>(Func<IEnumerable<R>> go)
            {
                trace = "";
                string outcome;
                try { outcome = "= " + string.Join(",", go()); }
                catch (Exception e) { outcome = "! " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName; }
                Console.WriteLine(outcome + trace);
            }

            public static void Generic<S, R>(S[] source, Func<S, R> selector)
            {
                var held = new List<S>(source);
                Write(() => source.Select(selector).ToArray());
                Write(() => source.Select(selector).ToList());
                Write(() => source.Select(selector).Skip(1).ToArray());
                Write(() => held.Select(selector).Skip(1).Take(1).ToList());
                Write(() => held.Select(selector).ToArray());
            }
        }
        """;

    [Fact]
    public void ACopyOfASelectOrOfItsWindowGivesWhatSystemLinqGives() => Parity.Intercepted(Copies, links: 54);

    [Fact]
    public void AToListOfEverySelectWindowHasTheCapacityOfSystemLinq() => Parity.Intercepted(Sized, links: 21);

    [Fact]
    public void ASubclassOfListSeesTheCallsOfSystemLinqThroughEverySelectWindow() =>
        Parity.Intercepted(Calls, links: 60);

    [Fact]
    public void ASelectorNeverRunsOutsideTheWindowOfItsChain()
    {
        var result = Parity.Intercepted(Program, links: 118);

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AListWithACountOfItsOwnGivesWhatSystemLinqGivesThroughEveryWindow() =>
        Parity.Intercepted(Miscounted, links: 51);
}
