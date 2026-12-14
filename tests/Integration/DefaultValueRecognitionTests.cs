using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DefaultValueRecognitionTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Func<int, bool> even = x => x % 2 == 0;
        Func<int, bool> big = x => x > 1;
        Func<int, bool> fallback = x => false;
        @ROOT@ a = @VALUE@;

        string Name(Func<int, bool>? f) =>
            f is null ? "null" : f == even ? "even" : f == big ? "big" : f == fallback ? "fallback" : "other";

        foreach (var probe in new[] { 2, 3, 4, -1 })
        {
            try { Console.WriteLine(Name(a.Where(f => f(probe)).@CALL@)); }
            catch (Exception e) { Console.WriteLine(e.GetType().FullName + " " + e.Message); }
        }
        """;

    public static TheoryData<bool, string> Forms
    {
        get
        {
            var data = new TheoryData<bool, string>();
            foreach (var method in new[] { "FirstOrDefault", "LastOrDefault", "SingleOrDefault" })
            {
                data.Add(false, method);
                data.Add(true, method);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void ADefaultValueCallOverASequenceOfPredicatesStaysOnSystemLinqAndIsReportedRefused(
        bool overList,
        string method)
    {
        var source = Source(overList, method + "(fallback)");

        Parity.Untouched(source);

        var refused = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));
        Assert.Equal(ReportDescriptors.RefusedId, refused.Id);
        Assert.Equal(method, refused.Link);
        Assert.Equal("Where." + method, refused.Chain);
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void ThePredicateFormOverTheSameSequenceIsIntercepted(bool overList, string method)
    {
        var source = Source(overList, method + "(f => f(1))");

        var result = Parity.Intercepted(source);

        Assert.Equal(2, Parity.InterceptorCount(result));
    }

    private static string Source(bool overList, string call) => Program
        .Replace("@ROOT@", overList ? "List<Func<int, bool>>" : "Func<int, bool>[]", StringComparison.Ordinal)
        .Replace("@VALUE@", overList ? "new() { even, big }" : "{ even, big }", StringComparison.Ordinal)
        .Replace("@CALL@", call, StringComparison.Ordinal);
}
