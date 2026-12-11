using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericReportAgreementTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine(G.Total(new[] { 1, 2 }, x => x) + G.Total(new List<string> { "a" }, x => x.Length));

        static class G
        {
            public static int Total<T>(T[] a, Func<T, int> f) => a.Select(f).Sum();

            public static int Total<T>(List<T> a, Func<T, int> f) => a.Where(x => x is not null).Select(f).Sum();

            public static int Size<T, U>(T[] a, Func<T, U> f) => a.Select(f).Count();

            public static List<T> Kept<T>(List<T> a, Func<T, bool> p) => a.Where(p).Where(p).ToList();

            public static int Twice<T>(T[] a, Func<T, T> f) => a.Select(f).Select(f).Count();

            public static IEnumerable<T> Lazy<T>(T[] a, Func<T, bool> p) => a.Where(p);

            public static int Indexed<T>(T[] a, Func<T, int, bool> p) => a.Where(p).Count();

            public static int Distinct<T>(T[] a, Func<T, bool> p) => a.Where(p).Distinct().Count();
        }
        """;

    [Fact]
    public void GenericChainIsInterceptedExactlyWhenAnInterceptorExistsAtItsLocation() =>
        ReportAgreementTests.AssertAgreement(Program);
}
