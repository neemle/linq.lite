using Xunit;

namespace LinqLite.Integration.Tests;

// Single tests, counters and reads that System.Linq does not have: each is out of the generated text, and the results,
// failures and lambda calls of those chains are still System.Linq's.
public sealed class SmallExtraShapeTests
{
    private const StringComparison Ordinal = StringComparison.Ordinal;

    private const string Behaviour = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 3, -2, 5, 8, 1 };
        var list = new List<int>(array);
        foreach (var at in new[] { int.MinValue, -1, 0, 4, 5, int.MaxValue })
        {
            Row(() => list.Select(x => Seen(x)).ElementAtOrDefault(at));
            Row(() => array.Select(x => Seen(x)).ElementAt(at));
        }

        Row(() => array.Select(x => Seen(x)).Last());
        Row(() => array.Select(x => Seen(x)).Select(x => x * 2).LastOrDefault());
        Row(() => new int[0].Select(x => Seen(x)).Last());
        Row(() => new int[0].Max());
        Row(() => new int[0].Min());
        foreach (var taken in new[] { -1, 0, 1, 2, 4, 9, int.MaxValue })
        {
            foreach (var skipped in new[] { 0, 1, 2, 9 })
            {
                Row(() => array.Where(x => Seen(x) > 0).Take(taken).Count());
                Row(() => list.Where(x => Seen(x) > 0).Skip(skipped).Take(taken).Count());
                Row(() => array.Where(x => Seen(x) > 0).Skip(skipped).Take(taken).Last());
                Row(() => list.Where(x => Seen(x) > 0).Take(taken).Skip(skipped).LastOrDefault());
                Row(() => array.Where(x => x > 0).Skip(skipped).Take(taken).Select(x => Seen(x)).Last());
                Row(() => array.Where(x => x > 0).Take(taken).Skip(skipped).Where(x => Seen(x) > 3).Count());
            }
        }

        foreach (var last in new[] { 0, 1, 3, 5, 9 })
        {
            Row(() => array.Where(x => Seen(x) > 0).Take(^last..).Sum());
        }

        foreach (var first in new[] { 0, 1, 3, 5, 9 })
        {
            Row(() => list.Take(^first..^3).First());
            Row(() => list.Select(x => Seen(x)).Take(^first..^3).Sum());
        }

        Row(() => array.Append(7).Select(x => Seen(x)).ToArray().Sum());
        Row(() => list.Prepend(7).Concat(array).Select(x => Seen(x)).ToList().Sum());
        Row(() => list.Append(7).Select(x => { if (list.Count < 7) list.Add(x); return x; }).ToArray().Sum());

        static int Seen(int x)
        {
            Console.Write(x + ";");
            return x;
        }

        static void Row(Func<int> run)
        {
            try { Console.WriteLine(run()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
        }
        """;

    // Where MemoryExtensions has Max and Min, the two calls over a bare array are not System.Linq's: nothing to leave.
    [Fact]
    public void TheResultsFailuresAndCallsAreThoseOfSystemLinq() => Parity.Intercepted(Behaviour, left:
    [
        .. new[] { "Max", "Min" }.Where(method => !SpanCalls.TakesOverOnAnArray(method))
            .Select(method => method + " LinkOutsideUnitTable"),
        "Sum LinkOutsideUnitTable", "Sum LinkOutsideUnitTable", "Sum LinkOutsideUnitTable",
    ]);

    [Theory]
    [InlineData("list.Select(x => x + 1).ElementAtOrDefault(1)", "(uint)index")]
    [InlineData("array.Where(x => x > 0).Take(5).Count()", "- remaining)")]
    [InlineData("array.Where(x => x > 0).Skip(2).Take(5).Last()", "found = remaining != ")]
    [InlineData("array.Append(7).Select(x => x + 1).ToArray()", "span[at] = ")]
    [InlineData("list.Take(^5..^3).First()", "if (lower != 2147483647)")]
    public void TheCheaperTestOrStoreIsWritten(string chain, string written) =>
        Assert.Contains(written, Written(chain), Ordinal);

    [Theory]
    [InlineData("array.Select(x => x + 1).Last()", "length != 0")]
    [InlineData("array.Append(7).Select(x => x + 1).ToArray()", "_ = span[at]")]
    public void TheExtraTestOrReadIsNotWritten(string chain, string gone) =>
        Assert.DoesNotContain(gone, Written(chain), Ordinal);

    [Fact]
    public void TheCountOfAFillingRingIsNotCheckedForOverflow()
    {
        const string Program = "using System.Linq; int[] array = { 1, 2 }; var made = array.Where(x => x > 0)"
            + ".Take(^3..).Sum();";

        var text = string.Concat(Harness.Run(Program).GeneratedSources);
        var filling = text.IndexOf("_seen = unchecked(", Ordinal);

        Assert.True(filling >= 0 && filling < text.IndexOf("_seen = checked(", Ordinal));
    }

    private static string Written(string chain)
    {
        var program = "using System.Collections.Generic; using System.Linq; int[] array = { 1, 2 }; "
            + "var list = new List<int>(array); var made = " + chain + ";";

        return string.Concat(Harness.Run(program).GeneratedSources);
    }
}
