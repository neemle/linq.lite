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

    private const string PulledCounts = """
        using System;
        using System.Linq;

        Console.WriteLine(G.Window(new[] { "a", "bb", "c" }, x => x + x, (x, i) => x + i));
        Console.WriteLine(G.Filtered(new[] { "a", "bb", "c" }, x => x + x, x => x.Length > 1, (x, i) => i > 0));

        static class G
        {
            public static int Window<T>(T[] a, Func<T, T> s, Func<T, int, T> y) =>
                a.Select(s).Skip(1).Select(y).Count();

            public static int Filtered<T>(T[] a, Func<T, T> s, Func<T, bool> w, Func<T, int, bool> p) =>
                a.Select(s).Where(w).Take(2).Where(p).Select(s).Count();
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
    public void AGenericSelectThatWouldPullOverACountIsRefusedAtThatLink()
    {
        var chains = ReportReader.Chains(Harness.Report(PulledCounts).Report);

        Assert.Equal(
            Enumerable.Repeat(("LinkOutsideUnitTable", "Select"), 2),
            chains.Select(chain => (chain.Reason, chain.Link)));
        Parity.Untouched(PulledCounts);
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
