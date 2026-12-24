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

        static class G
        {
            public static int Behind<T>(T[] a, Func<T, T> s, Func<T, int, T> y) => a.Select(s).Select(y).Count();

            public static int Twice<T>(List<T> a, Func<T, int, T> y) => a.Select(y).Select(y).Count();

            public static int Later<T>(T[] a, Func<T, T> s, Func<T, int, bool> p, Func<T, int, T> y) =>
                a.Select(s).Where(p).Select(y).Count();

            public static int Filtered<T>(T[] a, Func<T, int, T> y, Func<T, bool> w) =>
                a.Select(y).Where(w).Select(y).Count();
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
    public void AGenericIndexSelectBehindASelectIsRefusedAtThatLinkAndStaysOnSystemLinq()
    {
        var chains = ReportReader.Chains(Harness.Report(Refused).Report);

        Assert.Equal(
            Enumerable.Repeat(("LinkOutsideUnitTable", "Select"), 4),
            chains.Select(chain => (chain.Reason, chain.Link)));
        Parity.Untouched(Refused);
    }
}
