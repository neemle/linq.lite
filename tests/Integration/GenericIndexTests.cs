using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericIndexTests
{
    private const string Parts = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Func<string, string> s = x => x + x;
        Func<string, bool> w = x => x.Length > 1;
        Func<string, int, bool> p = (x, i) => i > 0;
        Func<string, int, string> y = (x, i) => x + i;
        var a = new[] { "a", "bb", "c" };
        Console.WriteLine(G.Behind(a, s, y));
        Console.WriteLine(G.Twice(new List<string>(a), y));
        Console.WriteLine(G.Later(a, s, p, y));
        Console.WriteLine(G.Filtered(a, y, w));
        Console.WriteLine(G.Filter(a, s, p));
        Console.WriteLine(G.Mapped(new List<string>(a), y, s));

        static class G
        {
            public static int Behind<T>(T[] a, Func<T, T> s, Func<T, int, T> y) => a.Select(s).Select(y).Count();

            public static int Twice<T>(List<T> a, Func<T, int, T> y) => a.Select(y).Select(y).Count();

            public static int Later<T>(T[] a, Func<T, T> s, Func<T, int, bool> p, Func<T, int, T> y) =>
                a.Select(s).Where(p).Select(y).Count();

            public static int Filtered<T>(T[] a, Func<T, int, T> y, Func<T, bool> w) =>
                a.Select(y).Where(w).Select(y).Count();

            public static int Filter<T>(T[] a, Func<T, T> s, Func<T, int, bool> p) =>
                a.Select(s).Where(p).Select(s).Count();

            public static int Mapped<T>(List<T> a, Func<T, int, T> y, Func<T, T> s) => a.Select(y).Select(s).Count();
        }
        """;

    private const string TwoTypes = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var words in new[] { new string[0], new[] { "a" }, new[] { "bb", "a", "dddd", "ccc", "eeeee" } })
        {
            var list = new List<string>(words);
            Func<string, int, int> y = (x, i) => { T.Enter("y", x, i); return x.Length + i; };
            Func<int, int, bool> p = (x, i) => { T.Enter("p", x, i); return (x + i) % 3 != 0; };
            Func<int, bool> w = x => { T.Enter("w", x, -1); return x > 1; };
            Func<string, int> s = x => { T.Enter("s", x, -1); return x.Length; };
            Func<int, int, string> back = (x, i) => { T.Enter("back", x, i); return x + "#" + i; };
            Func<int, string> name = x => { T.Enter("name", x, -1); return "n" + x; };
            T.Write(() => G.Kept(words, y, p, w));
            T.Write(() => H<string, int>.Kept(list, y, p, w));
            T.Write(() => G.First(words, y, p, w));
            T.Write(() => H<string, int>.Found(list, y, p, w, 4));
            T.Write(() => G.Back(words, s, back));
            T.Write(() => H<string, int>.Named(list, y, p, name));
            T.Write(() => G.Kept<string, int>(words, y, null!, w));
            T.Write(() => G.Back<string, int>(words, s, null!));
            T.Write(() => G.Kept<string, int>(null!, y, p, w));
        }

        static class G
        {
            public static string Kept<TIn, TOut>(
                TIn[] a, Func<TIn, int, TOut> y, Func<TOut, int, bool> p, Func<TOut, bool> w)
                where TIn : class, IComparable<TIn>
                where TOut : struct, IComparable<TOut> => string.Join(",", a.Select(y).Where(p).Where(w).ToList());

            public static TOut First<TIn, TOut>(
                TIn[] a, Func<TIn, int, TOut> y, Func<TOut, int, bool> p, Func<TOut, bool> w)
                where TIn : class, IComparable<TIn>
                where TOut : struct, IComparable<TOut> => a.Select(y).Where(p).First(w);

            public static string Back<TIn, TOut>(TIn[] a, Func<TIn, TOut> s, Func<TOut, int, TIn> back)
                where TIn : class, IComparable<TIn>
                where TOut : struct, IComparable<TOut> => string.Join(",", a.Select(s).Select(back).ToArray());
        }

        static class H<TIn, TOut>
            where TIn : class, IComparable<TIn>
            where TOut : struct, IComparable<TOut>
        {
            public static int Kept(List<TIn> a, Func<TIn, int, TOut> y, Func<TOut, int, bool> p, Func<TOut, bool> w) =>
                a.Select(y).Where(p).Where(w).Count();

            public static bool Found(
                List<TIn> a, Func<TIn, int, TOut> y, Func<TOut, int, bool> p, Func<TOut, bool> w, TOut value) =>
                a.Select(y).Where(p).Where(w).Contains(value);

            public static TIn? Named(
                List<TIn> a, Func<TIn, int, TOut> y, Func<TOut, int, bool> p, Func<TOut, TIn> name) =>
                a.Select(y).Where(p).Select(name).LastOrDefault();
        }

        static class T
        {
            public static void Enter<TValue>(string link, TValue x, int i) =>
                Console.Write(link + ":" + x + "@" + i + " ");

            public static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }
        }
        """;

    private const string Counted = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Func<int, int> f = x => { Console.Write("f" + x + " "); return x * 10; };
        for (var length = 0; length <= 6; length++)
        {
            int[] a = [.. Enumerable.Range(1, length)];
            var list = new List<int>(a);
            Write(() => G.Third(a, f));
            Write(() => G.Count(list, f));
        }

        static void Write<R>(Func<R> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
        }

        static class G
        {
            public static T Third<T>(T[] s, Func<T, T> f) =>
                s.Select((x, i) => x).Skip(1).Select(f).Skip(1).Skip(1).ElementAt(0);

            public static int Count<T>(List<T> s, Func<T, T> f) =>
                s.Select(f).Select((x, i) => x).Skip(1).Skip(1).Skip(1).Count();
        }
        """;

    // A count is no carrier level of its own, so a link's level is not its number.
    [Fact]
    public void AGenericChainWithCountsBetweenItsSelectsIsInterceptedAndEqualsSystemLinq()
    {
        var result = Parity.Intercepted(Counted);

        Assert.Null(result.Failure);
        var chains = ReportReader.Chains(Harness.Report(Counted).Report);
        var generic = chains.Where(chain => chain.Chain != "Range").ToList();
        Assert.Equal(2, generic.Count);
        Assert.All(generic, chain => Assert.Equal(string.Empty, chain.Reason));
        var root = Assert.Single(chains, chain => chain.Chain == "Range");
        Assert.Equal("RootTypeNotSupported", root.Reason);
    }

    [Fact]
    public void EveryGenericChainWithAnIndexFormEqualsSystemLinqWithEveryFaultAtEveryLink()
    {
        var result = Parity.Intercepted(GenericIndexPrograms.Source());

        Assert.Null(result.Failure);
        Assert.Equal(GenericIndexPrograms.Interceptors, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AGenericSiteThatMapsOneOpenTypeToAnotherEqualsSystemLinq()
    {
        var result = Parity.Intercepted(TwoTypes);

        Assert.Null(result.Failure);
        var chains = ReportReader.Chains(Harness.Report(TwoTypes).Report);
        // A chain that discovery misses runs System.Linq on both sides, so the six are counted.
        Assert.Equal(6, chains.Length);
        Assert.All(chains, chain => Assert.Equal(string.Empty, chain.Reason));
    }

    // System.Linq composes no Select there, so a generic virtual method would cost bytes it does not take.
    [Fact]
    public void AGenericSelectThatLinqDoesNotComposeIsInterceptedWithoutAGenericVirtualMethod()
    {
        var result = Parity.Intercepted(Parts);

        Assert.Null(result.Failure);
        Assert.Equal(21, Parity.InterceptorCount(result));
        var documents = result.GeneratedSources.Where(text => text.Contains("IFusedCount", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(6, documents.Count);
        Assert.All(documents, text => Assert.DoesNotContain("Next<U>", text, StringComparison.Ordinal));
    }
}
