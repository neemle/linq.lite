using Xunit;

namespace LinqLite.Integration.Tests;

// Where after a window: the window is the source of the where, so its lambdas run on the elements of the window, its
// list is read as the window reads it, and an empty or collapsed chain answers as System.Linq does.
public sealed class WindowWhereTests
{
    private const string Runner = """
        static class T
        {
            public static readonly StringBuilder Trace = new();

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

    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
        + "using System.Text;\n\n";

    // Every lambda throws on an element outside the window of its chain, and on every element of an empty one.
    private const string Armed = Header + """
        int[] array = { 1, 2, 3, 4, 5 };
        List<int> list = new(array);

        T.Write(() => array.Skip(2).Take(2).Where(W.Inside).Count());
        T.Write(() => array.Skip(2).Take(2).Where(W.Inside).Sum());
        T.Write(() => array.Skip(2).Take(2).Where(W.Inside).Last());
        T.Write(() => array.Skip(2).Take(2).Where(W.Inside).ElementAt(1));
        T.Write(() => array.Select(x => W.Shown(x)).Skip(2).Take(2).Where(W.Tens).Max());
        T.Write(() => array.Select(x => W.Shown(x)).Skip(2).Take(2).Where(W.Tens).Select(x => x + 1)
            .Single(x => x > 40));
        T.Write(() => string.Join(",", list.Skip(2).Take(2).Where(W.Inside).ToArray()));
        T.Write(() => string.Join(",", list.Skip(2).Select(x => W.Shown(x)).Take(2).Where(W.Tens).ToList()));
        T.Write(() => list.Select(x => W.Shown(x)).Skip(2).Take(2).Where(W.Tens).Contains(40));
        T.Write(() => list.Take(4).Skip(2).Where(W.Inside).Where(W.Inside).Aggregate((t, x) => t * 10 + x));

        T.Write(() => array.Skip(5).Where(W.Never).Count());
        T.Write(() => array.Take(0).Where(W.Never).First());
        T.Write(() => array.Take(2).Skip(2).Where(W.Never).Sum());
        T.Write(() => array.Take(2).Skip(5).Where(W.Never).Last());
        T.Write(() => array.Take(2).Skip(5).Where(W.Never).ElementAt(0));
        T.Write(() => array.Take(0).Where(W.Never).Select(x => W.Never(x)).Min());
        T.Write(() => string.Join(",", array.Select(x => W.Shown(x)).Skip(9).Where(W.Never).ToArray()));
        T.Write(() => list.Take(0).Where(W.Never).FirstOrDefault());
        T.Write(() => list.Skip(9).Where(W.Never).Single());
        T.Write(() => string.Join(",", list.Select(x => W.Never(x) ? 1 : 0).Skip(9).Where(x => x > 0).ToList()));
        T.Write(() => new int[0].Skip(1).Where(W.Never).Count());
        T.Write(() => new List<int>().Skip(1).Where(W.Never).Count());

        static class W
        {
            public static bool Inside(int x)
            {
                T.Trace.Append(" w").Append(x);
                return x is 3 or 4 ? true : throw new NotSupportedException("outside " + x);
            }

            public static bool Never(int x) => throw new NotSupportedException("empty " + x);

            public static int Shown(int x)
            {
                T.Trace.Append(" s").Append(x);
                return x is 3 or 4 ? x * 10 : throw new NotSupportedException("outside " + x);
            }

            public static bool Tens(int x)
            {
                T.Trace.Append(" t").Append(x);
                return x % 10 == 0;
            }
        }


        """ + Runner;

    // Each null lambda raises at its own link, over a window, over a collapsed chain and over the empty array.
    private const string Nulls = Header + """
        foreach (var source in new[] { new int[0], new[] { 1, 2, 3 } })
        {
            foreach (var skip in new[] { -1, 1, 9 })
            {
                T.Write(() => source.Skip(skip).Where((Func<int, bool>)null!).Count());
                T.Write(() => source.Skip(skip).Where(x => x > 0).Where((Func<int, bool>)null!).Count());
                T.Write(() => source.Skip(skip).Where(x => x > 0).Select((Func<int, int>)null!).Count());
                T.Write(() => source.Skip(skip).Where(x => x > 0).Count((Func<int, bool>)null!));
                T.Write(() => source.Take(skip).Where((Func<int, bool>)null!).Sum());
                T.Write(() => source.Take(skip).Where(x => x > 0).Select((Func<int, int>)null!).Sum());
                T.Write(() => new List<int>(source).Skip(skip).Where((Func<int, bool>)null!).Sum());
                T.Write(() => source.Select(x => x).Skip(skip).Where((Func<int, bool>)null!).Sum());
                T.Write(() => new List<int>(source).Select(x => x).Skip(skip).Where((Func<int, bool>)null!).Sum());
            }
        }

        """ + Runner;

    // Every Count and indexer read through IList<T> is written beside the lambdas, the Count of Falling is 0 after its
    // first answer, and Odd reports a Count of its own.
    private const string Calls = Header + """
        foreach (var skip in new[] { -1, 0, 1, 3, 9 })
        {
            foreach (var take in new[] { 1, 2, 9 })
            {
                Both(() => new Traced { 1, 2, 3, 4 }, skip, take);
                Both(() => new Falling { 1, 2, 3, 4 }, skip, take);
            }

            foreach (var reported in new[] { int.MinValue, -1, 0, 1, 3, int.MaxValue })
            {
                Both(() => new Odd(reported) { 1, 2, 3, 4 }, skip, 3);
            }
        }

        static void Both(Func<List<int>> make, int skip, int take)
        {
            T.Write(() => make().Skip(skip).Take(take).Where(W.P).Count());
            T.Write(() => make().Skip(skip).Where(W.P).Any());
            T.Write(() => make().Skip(skip).Take(take).Where(W.P).First());
            T.Write(() => make().Skip(skip).Take(take).Where(W.P).Last());
            T.Write(() => make().Skip(skip).Take(take).Where(W.P).SingleOrDefault());
            T.Write(() => make().Skip(skip).Take(take).Where(W.P).ElementAt(1));
            T.Write(() => make().Skip(skip).Take(take).Where(W.P).ElementAtOrDefault(-1));
            T.Write(() => make().Skip(skip).Take(take).Where(W.P).Contains(2));
            T.Write(() => make().Skip(skip).Take(take).Where(W.P).Sum());
            T.Write(() => string.Join(",", make().Skip(skip).Take(take).Where(W.P).ToArray()));
            T.Write(() => string.Join(",", make().Skip(skip).Take(take).Where(W.P).Select(W.S).ToList()));
            T.Write(() => make().Select(W.S).Skip(skip).Take(take).Where(W.P).Max());
            T.Write(() => make().Skip(skip).Select(W.S).Take(take).Where(W.P).Select(W.S).Last(W.P));
            T.Write(() => make().Skip(skip).Where(W.P).Select(W.S).Where(W.P).Aggregate((x, y) => x + y));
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

        class Odd(int reported) : Traced
        {
            protected override int Answer()
            {
                base.Answer();
                return reported;
            }
        }

        static class W
        {
            public static bool P(int x)
            {
                T.Trace.Append(" p").Append(x);
                return x % 2 == 0;
            }

            public static int S(int x)
            {
                T.Trace.Append(" s").Append(x);
                return x * 3 + 1;
            }
        }


        """ + Runner;

    // A dead Skip over a list select leaves the list where of the select, with the version check of the list; a live
    // Skip walks the window, which reads the changed list on.
    private const string DeadSkip = Header + """
        foreach (var skip in new[] { -1, 0, 1 })
        {
            foreach (var again in new[] { -1, 0, 1 })
            {
                T.Write(() => Changed(a => a.Select(x => x).Skip(skip).Where(x => Grow(a, x)).Count()));
                T.Write(() => Changed(a => a.Select(x => x).Skip(skip).Skip(again).Where(x => Grow(a, x)).Sum()));
                T.Write(() => Changed(a => a.Select(x => Grown(a, x)).Skip(skip).Where(x => x > 0).First(x => x > 2)));
                T.Write(() => Changed(a => a.Select(x => x).Skip(skip).Select(x => x).Skip(again).Where(x => Grow(a, x))
                    .Last()));
                T.Write(() => Changed(a => string.Join(",", a.Select(x => x).Skip(skip).Where(x => Grow(a, x))
                    .Select(x => x + 1).ToArray())));
                T.Write(() => Changed(a => a.Select(x => x).Skip(skip).Where(x => x > 0).Select(x => Grown(a, x))
                    .Where(x => x > 1).ElementAt(1)));
                T.Write(() => Changed(a => string.Join(",", G.Listed(a, skip, x => Grow(a, x)))));
                T.Write(() => Changed(a => G.Folded(a, skip, x => Grow(a, x))));
            }
        }

        static R Changed<R>(Func<List<int>, R> go) => go(new List<int> { 1, 2, 3, 4 });

        static bool Grow(List<int> list, int x)
        {
            T.Trace.Append(" w").Append(x);
            if (list.Count < 6) list.Add(list.Count + 1);
            return true;
        }

        static int Grown(List<int> list, int x)
        {
            Grow(list, x);
            return x;
        }

        static class G
        {
            public static List<X> Listed<X>(List<X> a, int skip, Func<X, bool> p) =>
                a.Select(x => x).Skip(skip).Where(p).ToList();

            public static int Folded<X>(List<X> a, int skip, Func<X, bool> p) =>
                a.Select(x => x).Skip(skip).Take(9).Where(p).Count();
        }


        """ + Runner;

    // Generic call sites, with a reference and a value element: one carrier, two, and the layered carriers of a chain
    // with a Select.
    private const string Generic = Header + """
        string[] words = { "a", "bb", "ccc", "dd", "e" };
        long[] longs = { 5, 6, 7, 8, 9 };

        foreach (var first in new[] { -1, 0, 1, 2, 5, int.MaxValue })
        {
            foreach (var second in new[] { 0, 1, 2, int.MaxValue })
            {
                G.Run(words, first, second, x => x + "!", x => x.Length > 1, "ccc!");
                G.Run(longs, first, second, x => x + 1, x => x > 6, 8L);
                G.Run(new List<string>(words), first, second, x => x + "!", x => x.Length > 1, "ccc!");
                G.Run(new List<long>(longs), first, second, x => x + 1, x => x > 6, 8L);
                G.Numbers(words, first, second, x => x.Length);
                G.Numbers(new List<long>(longs), first, second, x => (int)x);
            }
        }

        string[] manyWords =
        {
            "a", "bb", "ccc", "dd", "e", "ffff", "g", "hh", "iii",
            "j", "kk", "lll", "mmmm", "n", "oo", "ppp", "q",
        };
        long[] manyLongs = { 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21 };

        foreach (var first in new[] { 1, 3, 8, 15 })
        {
            foreach (var second in new[] { 1, 3, 7 })
            {
                G.Run(manyWords, first, second, x => x + "!", x => x.Length > 1, "ccc!");
                G.Run(manyLongs, first, second, x => x + 1, x => x > 6, 8L);
                G.Run(new List<string>(manyWords), first, second, x => x + "!", x => x.Length > 1, "ccc!");
                G.Run(new List<long>(manyLongs), first, second, x => x + 1, x => x > 6, 8L);
                G.Numbers(manyWords, first, second, x => x.Length);
                G.Numbers(new List<long>(manyLongs), first, second, x => (int)x);
            }
        }

        static class G
        {
            public static void Run<X>(X[] a, int f, int s, Func<X, X> m, Func<X, bool> p, X value)
            {
                T.Write(() => a.Skip(f).Where(p).Count());
                T.Write(() => a.Skip(f).Take(s).Where(p).First());
                T.Write(() => a.Skip(f).Take(s).Where(p).Where(p).LastOrDefault());
                T.Write(() => a.Skip(f).Take(s).Where(p).Single(p));
                T.Write(() => a.Skip(f).Take(s).Skip(f).Take(s).Where(p).Any());
                T.Write(() => string.Join(",", a.Skip(f).Take(s).Where(p).ToList()));
                T.Write(() => string.Join(",", a.Skip(f).Where(p).Select(m).ToArray()));
                T.Write(() => a.Skip(f).Take(s).Where(p).Select(m).Where(p).Contains(value));
                T.Write(() => a.Select(m).Skip(f).Where(p).ElementAt(1));
                T.Write(() => a.Select(m).Skip(f).Take(s).Where(p).Select(m).Where(p).Select(m).Last(p));
                T.Write(() => a.Skip(f).Select(m).Take(s).Where(p).Aggregate((x, y) => y));
                T.Write(() => a.Take(s).Where(p).Select(m).Count(p));
            }

            public static void Run<X>(List<X> a, int f, int s, Func<X, X> m, Func<X, bool> p, X value)
            {
                T.Write(() => a.Skip(f).Where(p).Count());
                T.Write(() => a.Skip(f).Take(s).Where(p).FirstOrDefault());
                T.Write(() => a.Skip(f).Take(s).Where(p).Where(p).Last());
                T.Write(() => string.Join(",", a.Skip(f).Where(p).Select(m).ToList()));
                T.Write(() => a.Skip(f).Take(s).Where(p).Select(m).Where(p).Contains(value));
                T.Write(() => a.Select(m).Skip(f).Where(p).ElementAtOrDefault(1));
                T.Write(() => a.Select(m).Skip(f).Take(s).Where(p).Select(m).Where(p).Select(m).Any(p));
                T.Write(() => string.Join(",", a.Skip(f).Select(m).Take(s).Where(p).ToArray()));
                T.Write(() => a.Select(m).Skip(f).Skip(s).Where(p).Count(p));
            }

            public static void Numbers<X>(X[] a, int f, int s, Func<X, int> m)
            {
                T.Write(() => a.Select(m).Skip(f).Take(s).Where(x => x > 1).Sum());
                T.Write(() => a.Skip(f).Select(m).Where(x => x > 1).Min());
                T.Write(() => a.Select(m).Take(s).Skip(f).Where(x => x > 1).Max());
            }

            public static void Numbers<X>(List<X> a, int f, int s, Func<X, int> m)
            {
                T.Write(() => a.Select(m).Skip(f).Where(x => x > 1).Sum());
                T.Write(() => a.Skip(f).Take(s).Where(x => x != null).Select(m).Max());
            }
        }


        """ + Runner;

    // The capacity of the default System.Linq; the size-optimised one of NativeAOT grows its list instead.
    private const string Sized = Header + """
        int[] array = Enumerable.Range(0, 100).ToArray();
        List<int> list = new(array);

        foreach (var (skip, take) in new[] { (-1, 200), (0, 5), (2, 5), (10, 80), (95, 9), (200, 1) })
        {
            Console.WriteLine(array.Skip(skip).Take(take).Where(x => x % 2 == 0).ToList().Capacity);
            Console.WriteLine(list.Skip(skip).Take(take).Where(x => x % 2 == 0).ToList().Capacity);
            Console.WriteLine(array.Select(x => x + 1).Skip(skip).Take(take).Where(x => x > 3).ToList().Capacity);
            Console.WriteLine(list.Select(x => x + 1).Skip(skip).Where(x => x > 3).ToList().Capacity);
        }
        """;

    [Fact]
    public void AToListOfAWhereOverAWindowHasTheCapacityOfSystemLinq() => Parity.Intercepted(Sized, links: 19);

    [Fact]
    public void NoLambdaRunsOutsideTheWindowOfItsChain()
    {
        var result = Parity.Intercepted(Armed, links: 88);

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ANullLambdaRaisesAtItsOwnLinkWithTheParameterNameOfSystemLinq()
    {
        var result = Parity.Intercepted(Nulls, links: 32);

        Assert.Contains("! ArgumentNullException predicate", result.Output, StringComparison.Ordinal);
        Assert.Contains("! ArgumentNullException selector", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ASubclassOfListSeesTheCallsOfSystemLinqThroughAWhereOverItsWindow() =>
        Parity.Intercepted(Calls, links: 60);

    [Fact]
    public void AWhereAfterADeadSkipOverAListSelectKeepsTheVersionCheckOfTheList()
    {
        var result = Parity.Intercepted(DeadSkip, links: 39);

        Assert.Contains("! InvalidOperationException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AGenericSiteWhereAfterAWindowGivesWhatSystemLinqGives() => Parity.Intercepted(Generic, links: 124);
}
