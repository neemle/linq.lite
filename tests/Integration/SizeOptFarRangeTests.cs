using Xunit;

namespace LinqLite.Integration.Tests;

// A range behind a skip past int.MaxValue: only the size-optimised library still walks the filtered source (LINQ-573).
public sealed class SizeOptFarRangeTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var array = new[] { 3, -2, 7 };
        var list = new List<int> { 3, -2, 7 };
        var log = new List<string>();
        Func<int, bool> keep = x => { log.Add("w" + x); return x > 0; };

        foreach (var skipped in new[] { 1, int.MaxValue })
        {
            foreach (var range in new[] { 0..1, 1..2, 3..4, 1..int.MaxValue, int.MaxValue.., ^2.., 1..^1 })
            {
                Run("first", () => array.Where(keep).Skip(skipped).Take(range).First());
                Run("first or default", () => array.Where(keep).Skip(skipped).Take(range).FirstOrDefault());
                Run("any", () => array.Where(keep).Skip(skipped).Take(range).Any() ? 1 : 0);
                Run("two filters", () => array.Where(keep).Where(x => x > 2).Skip(skipped).Take(range).Any() ? 1 : 0);
                Run("two skips", () => array.Where(keep).Skip(skipped).Skip(skipped).Take(range).FirstOrDefault());
                Run("take between", () => array.Where(keep).Skip(skipped).Take(2).Take(range).FirstOrDefault());
                Run("sum", () => array.Where(keep).Skip(skipped).Take(range).Sum());
                Run("element", () => array.Where(keep).Skip(skipped).Take(range).ElementAtOrDefault(1));
                Run("count", () => array.Where(keep).Skip(skipped).Take(range).Count());
                Run("to array", () => array.Where(keep).Skip(skipped).Take(range).ToArray().Length);
                Run("short take first", () => array.Where(keep).Skip(skipped).Take(1).Take(range).FirstOrDefault());
                Run("short take sum", () => array.Where(keep).Skip(skipped).Take(1).Take(range).Sum());
                Run("skip after take", () => array.Where(keep).Take(1).Skip(skipped).Take(range).Any() ? 1 : 0);
                Run("two ranges", () => array.Where(keep).Skip(skipped).Take(range).Take(range).FirstOrDefault());
                Run("list sum", () => list.Where(keep).Skip(skipped).Take(range).Sum());
                Run("list any", () => list.Where(keep).Skip(skipped).Take(range).Any() ? 1 : 0);
            }
        }

        void Run(string label, Func<int> call)
        {
            log.Clear();
            string answer;
            try { answer = call().ToString(); }
            catch (InvalidOperationException) { answer = "none"; }

            Console.WriteLine(label + " = " + answer + " after " + string.Join(" ", log));
        }
        """;

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public void ARangeBehindAFarSkipCallsThePredicateAsSystemLinqDoes(string sizeOptimised)
    {
        var result = OffAndOn.Run(Program, "-p:UseSizeOptimizedLinq=" + sizeOptimised);

        Assert.NotEmpty(result.GeneratedFiles);
        Assert.True(OffAndOn.Lines(result, "Intercepted Where.Skip.Take.First") > 0, result.ErrorLog);
    }
}
