using Xunit;

namespace LinqLite.Integration.Tests;

// Generic call sites over a window, with a reference and a value element, one carrier and two.
public sealed class WindowGenericTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        string[] words = { "a", "bb", "ccc", "dd", "e" };
        long[] longs = { 5, 6, 7, 8, 9 };

        foreach (var first in new[] { -1, 0, 1, 2, 5, int.MaxValue })
        {
            foreach (var second in new[] { 0, 1, 2, int.MaxValue })
            {
                var of = first + " " + second;
                G.Array(of, words, first, second, x => x.Length > 1, "ccc");
                G.Array(of, longs, first, second, x => x > 6, 7L);
                G.List(of, new List<string>(words), first, second, x => x.Length > 1, "ccc");
                G.List(of, new List<long>(longs), first, second, x => x > 6, 7L);
                G.Selected(of, words, first, second, x => x + "!", x => x.Length > 2, "ccc!");
                G.Selected(of, longs, first, second, x => x + 1, x => x > 7, 8L);
                G.Selected(of, new List<string>(words), first, second, x => x + "!", x => x.Length > 2, "ccc!");
                G.Selected(of, new List<long>(longs), first, second, x => x + 1, x => x > 7, 8L);
                G.Numbers(of, words, first, second, x => x.Length);
                G.Numbers(of, new List<long>(longs), first, second, x => (int)x);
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
                var of = "long " + first + " " + second;
                G.Array(of, manyWords, first, second, x => x.Length > 1, "ccc");
                G.Array(of, manyLongs, first, second, x => x > 6, 7L);
                G.List(of, new List<string>(manyWords), first, second, x => x.Length > 1, "ccc");
                G.List(of, new List<long>(manyLongs), first, second, x => x > 6, 7L);
                G.Selected(of, manyWords, first, second, x => x + "!", x => x.Length > 2, "ccc!");
                G.Selected(of, manyLongs, first, second, x => x + 1, x => x > 7, 8L);
                G.Selected(of, new List<string>(manyWords), first, second, x => x + "!", x => x.Length > 2, "ccc!");
                G.Selected(of, new List<long>(manyLongs), first, second, x => x + 1, x => x > 7, 8L);
                G.Numbers(of, manyWords, first, second, x => x.Length);
                G.Numbers(of, new List<long>(manyLongs), first, second, x => (int)x);
            }
        }

        static class G
        {
            public static void Array<T>(string of, T[] a, int f, int s, Func<T, bool> p, T value)
            {
                Out.Write(of, () => a.Skip(f).Count());
                Out.Write(of, () => a.Skip(f).Take(s).Any());
                Out.Write(of, () => a.Skip(f).Take(s).First());
                Out.Write(of, () => a.Skip(f).Take(s).FirstOrDefault(p));
                Out.Write(of, () => a.Skip(f).Take(s).Last());
                Out.Write(of, () => a.Skip(f).Take(s).LastOrDefault(p));
                Out.Write(of, () => a.Skip(f).Take(s).Single());
                Out.Write(of, () => a.Skip(f).Take(s).Single(p));
                Out.Write(of, () => a.Skip(f).Take(s).ElementAt(1));
                Out.Write(of, () => a.Skip(f).Take(s).Contains(value));
                Out.Write(of, () => a.Skip(f).Take(s).Count(p));
                Out.Write(of, () => a.Skip(f).Take(s).All(p));
                Out.Write(of, () => string.Join(",", a.Skip(f).Take(s).ToArray()));
                Out.Write(of, () => string.Join(",", a.Skip(f).Take(s).ToList()));
                Out.Write(of, () => a.Skip(f).Take(s).Aggregate((x, y) => y));
                Out.Write(of, () => a.Skip(f).Take(s).Aggregate(0, (n, x) => n + 1));
                Out.Write(of, () => a.Skip(f).Take(s).Skip(f).Take(s).Skip(f).Count());
                Out.Write(of, () => string.Join(",", a.Take(s).Skip(f).Take(s).Skip(f).ToList()));
            }

            public static void Selected<T>(
                string of, T[] a, int f, int s, Func<T, T> m, Func<T, bool> p, T value)
            {
                Out.Write(of, () => a.Select(x => G2.Traced("a", m(x))).Skip(f).Count());
                Out.Write(of, () => a.Select(x => G2.Traced("b", m(x))).Skip(f).Take(s).Any());
                Out.Write(of, () => a.Select(x => G2.Traced("c", m(x))).Take(s).Skip(f).First());
                Out.Write(of, () => a.Select(x => G2.Traced("d", m(x))).Skip(f).Take(s).LastOrDefault(p));
                Out.Write(of, () => a.Select(x => G2.Traced("e", m(x))).Skip(f).Single(p));
                Out.Write(of, () => a.Select(x => G2.Traced("f", m(x))).Skip(f).ElementAt(1));
                Out.Write(of, () => a.Select(x => G2.Traced("g", m(x))).Take(s).Contains(value));
                Out.Write(of, () => string.Join(",", a.Select(x => G2.Traced("h", m(x))).Skip(f).Take(s).ToArray()));
                Out.Write(of, () => string.Join(",", a.Skip(f).Take(s).Select(x => G2.Traced("i", m(x))).ToList()));
                Out.Write(of, () => a.Skip(f).Select(x => G2.Traced("j", m(x))).Take(s).Skip(f).Count(p));
                Out.Write(of, () => a.Select(x => G2.Traced("k", m(x))).Skip(f).Select(x => G2.Traced("l", x))
                    .Take(s).Aggregate((x, y) => y));
                Out.Write(of, () => a.Take(s).Select(x => G2.Traced("m", m(x))).Select(x => G2.Traced("n", x))
                    .Skip(f).Last());
                Out.Write(of, () => a.Skip(f).Take(s).Select(x => G2.Traced("o", m(x))).Any(p));
            }

            public static void Selected<T>(
                string of, List<T> a, int f, int s, Func<T, T> m, Func<T, bool> p, T value)
            {
                Out.Write(of, () => a.Select(x => G2.Traced("a", m(x))).Skip(f).Count());
                Out.Write(of, () => a.Select(x => G2.Traced("c", m(x))).Take(s).Skip(f).First());
                Out.Write(of, () => a.Select(x => G2.Traced("f", m(x))).Skip(f).ElementAtOrDefault(1));
                Out.Write(of, () => a.Select(x => G2.Traced("g", m(x))).Skip(f).Contains(value));
                Out.Write(of, () => string.Join(",", a.Select(x => G2.Traced("h", m(x))).Skip(f).ToArray()));
                Out.Write(of, () => string.Join(",", a.Select(x => G2.Traced("i", m(x))).Skip(f).Skip(s).ToList()));
                Out.Write(of, () => a.Skip(f).Select(x => G2.Traced("j", m(x))).Take(s).All(p));
                Out.Write(of, () => a.Select(x => G2.Traced("k", m(x))).Skip(f).Select(x => G2.Traced("l", x))
                    .Last(p));
            }

            public static void Numbers<T>(string of, T[] a, int f, int s, Func<T, int> m)
            {
                Out.Write(of, () => a.Select(x => G2.Traced("s", m(x))).Skip(f).Take(s).Sum());
                Out.Write(of, () => a.Skip(f).Select(x => G2.Traced("t", m(x))).Take(s).Min());
                Out.Write(of, () => a.Select(x => G2.Traced("u", m(x))).Take(s).Skip(f).Max());
            }

            public static void Numbers<T>(string of, List<T> a, int f, int s, Func<T, int> m)
            {
                Out.Write(of, () => a.Select(x => G2.Traced("s", m(x))).Skip(f).Sum());
                Out.Write(of, () => a.Skip(f).Take(s).Select(x => G2.Traced("t", m(x))).Max());
            }

            public static void List<T>(string of, List<T> a, int f, int s, Func<T, bool> p, T value)
            {
                Out.Write(of, () => a.Skip(f).Count());
                Out.Write(of, () => a.Skip(f).Take(s).First());
                Out.Write(of, () => a.Skip(f).Take(s).LastOrDefault(p));
                Out.Write(of, () => a.Skip(f).Take(s).ElementAtOrDefault(1));
                Out.Write(of, () => a.Skip(f).Take(s).Contains(value));
                Out.Write(of, () => a.Skip(f).Take(s).SingleOrDefault(p));
                Out.Write(of, () => string.Join(",", a.Skip(f).Take(s).ToArray()));
                Out.Write(of, () => string.Join(",", a.Skip(f).Take(s).Skip(f).Take(s).ToList()));
            }
        }

        static class G2
        {
            public static T Traced<T>(string at, T x)
            {
                Console.Write(at + x + ";");
                return x;
            }
        }

        static class Out
        {
            public static void Write<R>(string of, Func<R> go)
            {
                try { Console.WriteLine(of + " " + go()); }
                catch (Exception e)
                {
                    Console.WriteLine(of + " " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName);
                }
            }
        }
        """;

    [Fact]
    public void AGenericSiteOverAWindowGivesWhatSystemLinqGives() => Parity.Intercepted(Program);
}
