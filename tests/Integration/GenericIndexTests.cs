using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericIndexTests
{
    private const string Refused = """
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

    private const string Stepless = """
        using System;
        using System.Linq;

        Func<string, int, bool> p = (x, i) => i > 0;
        Func<string, string> s = x => x + x;
        Func<string, string, string> f = (total, x) => total + x;
        var a = new[] { "a", "bb", "c" };
        Console.WriteLine(G.Seeded(a, p, s, ">", f));
        Console.WriteLine(G.Selected(a, p, s, ">", f));

        static class G
        {
            public static T Seeded<T>(T[] a, Func<T, int, bool> p, Func<T, T> s, T seed, Func<T, T, T> f) =>
                a.Where(p).Select(s).Aggregate(seed, f);

            public static T Selected<T>(T[] a, Func<T, int, bool> p, Func<T, T> s, T seed, Func<T, T, T> f) =>
                a.Where(p).Select(s).Aggregate(seed, f, total => total);
        }
        """;

    [Fact]
    public void EveryGenericChainWithAnIndexFormEqualsSystemLinqWithEveryFaultAtEveryLink()
    {
        var result = Parity.Intercepted(GenericIndexPrograms.Source());

        Assert.Null(result.Failure);
        Assert.Equal(GenericIndexPrograms.Interceptors, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AGenericSelectThatLinqDoesNotComposeIsRefusedAtThatLinkAndStaysOnSystemLinq()
    {
        var chains = ReportReader.Chains(Harness.Report(Refused).Report);

        Assert.Equal(
            Enumerable.Repeat(("LinkOutsideUnitTable", "Select"), 6),
            chains.Select(chain => (chain.Reason, chain.Link)));
        Parity.Untouched(Refused);
    }

    // A stepped accumulator has no local for the counter of an index link, so such a fold is not intercepted.
    [Fact]
    public void AGenericFoldOfTheElementTypeOverAnIndexFormStaysOnSystemLinq()
    {
        var chains = ReportReader.Chains(Harness.Report(Stepless).Report);

        Assert.Equal(
            Enumerable.Repeat(("TerminalNotEmitted", "Aggregate"), 2),
            chains.Select(chain => (chain.Reason, chain.Link)));
        Parity.Untouched(Stepless);
    }
}
