using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ThrowingArgumentTests
{
    private const long MaxCarrierBytes = 64;

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        ROOT a = VALUE;
        for (var i = 0; i < 500; i++) Next(a);
        for (var i = 0; i < 200; i++) Cycle(a);
        for (var i = 0; i < 500; i++) Next(a);
        long cycles = 0, afterThrow = 0, second = 0, worstAfter = 0, worstSecond = 0;
        const int rounds = 1000;
        for (var i = 0; i < rounds; i++)
        {
            var start = GC.GetAllocatedBytesForCurrentThread();
            Cycle(a);
            var mid = GC.GetAllocatedBytesForCurrentThread();
            Next(a);
            var next = GC.GetAllocatedBytesForCurrentThread();
            Next(a);
            var end = GC.GetAllocatedBytesForCurrentThread();
            cycles += mid - start;
            afterThrow += next - mid;
            second += end - next;
            worstAfter = Math.Max(worstAfter, next - mid);
            worstSecond = Math.Max(worstSecond, end - next);
        }

        long[] line = [cycles / rounds, afterThrow / rounds, second / rounds, worstAfter, worstSecond];
        Console.WriteLine(string.Join(" ", line));

        static int Next(ROOT a) => Run(a);

        static void Cycle(ROOT a)
        {
            Boom.Armed = true;
            try
            {
                Run(a);
            }
            catch (InvalidOperationException)
            {
            }

            Boom.Armed = false;
        }

        static int Run(ROOT a) => a.Where(x => x > 1).Select(Boom.Map()).Sum();

        static class Boom
        {
            public static bool Armed;

            public static Func<int, int> Map() => Armed ? throw new InvalidOperationException("boom") : x => x * 2;
        }
        """;

    [Theory]
    [InlineData("int[]", "{ 1, 2, 3, 4, 5, 6, 7, 8 }", "a")]
    [InlineData("List<int>", "new() { 1, 2, 3, 4, 5, 6, 7, 8 }", "a")]
    [InlineData("int[]", "{ 1 }", "Enumerable.Range(1, 8)")]
    [InlineData("int[]", "{ 1 }", "Enumerable.Repeat(3, 8)")]
    public void ArgumentThatThrowsBetweenTheFirstLinkAndTheTerminalCostsOneCarrierAtTheNextCallOfTheSite(
        string root,
        string value,
        string start)
    {
        var source = Program.Replace("ROOT", root).Replace("VALUE", value).Replace("a.Where", start + ".Where");

        var on = ThrowCosts.Of(Harness.Run(source));
        var off = ThrowCosts.Of(Harness.Classic(source));

        TestContext.Current.TestOutputHelper?.WriteLine(
            root + " from " + start
            + " bytes: throwing call, next call, call after that, worst next call, worst call after that: "
            + "generator on " + on + ", generator off " + off);
        Assert.True(on.AfterThrow > 0, "the orphaned carrier is replaced by a new one");
        Assert.True(on.WorstAfterThrow <= MaxCarrierBytes, "more than one carrier: " + on.WorstAfterThrow);
        Assert.Equal(0, on.Second);
        Assert.Equal(0, on.WorstSecond);
        Assert.True(on.Throwing <= off.Throwing, "throwing call: on " + on.Throwing + " bytes, off " + off.Throwing);
    }
}
