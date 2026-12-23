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
