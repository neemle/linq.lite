using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReentrancyTests
{
    private const string Header =
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Threading;\nusing "
            + "System.Threading.Tasks;\n\n";

    [Fact]
    public void SameSiteRecursionThroughTheLambdaBody()
    {
        var source = Header + """
            Console.WriteLine(Rec.Run(new[] { 1, 2, 3, 4 }, 0));
            Console.WriteLine(Rec.Run(new[] { 1, 2, 3, 4 }, 3));
            Console.WriteLine(Rec.Run(new[] { 1, 2, 3, 4 }, 3));

            static class Rec
            {
                public static int Run(int[] a, int depth) =>
                    depth == 0
                        ? a.Length
                        : a.Where(x => { Console.WriteLine("p" + depth + ":" + x); return x <= Run(a, depth - 1); })
                            .Select(x => x * depth).Sum();
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(3, Parity.InterceptorCount(result));
    }

    [Fact]
    public void SameSiteRecursionThroughTheArgumentExpressionOfTheSecondLink()
    {
        var source = Header + """
            Console.WriteLine(Rec.Run(new[] { 1, 2, 3, 4, 5 }, -1));
            Console.WriteLine(Rec.Run(new[] { 1, 2, 3, 4, 5 }, 3));
            Console.WriteLine(Rec.Run(new[] { 1, 2, 3, 4, 5 }, 3));

            static class Rec
            {
                public static int Run(int[] a, int depth) => a.Where(x => x > 0).Where(Limit(a, depth - 1)).Count();

                private static Func<int, bool> Limit(int[] a, int depth)
                {
                    var limit = depth < 0 ? 4 : Run(a, depth) + 1;
                    return x => { Console.WriteLine("l" + depth + ":" + x); return x <= limit; };
                }
            }
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void SameSiteRecursionThroughTheArgumentOfTheFirstLinkAndTheSelector()
    {
        var source = Header + """
            Console.WriteLine(Rec.Run(new[] { 1, 2, 3 }, -1));
            Console.WriteLine(Rec.Run(new[] { 1, 2, 3 }, 3));
            Console.WriteLine(Rec.Run(new[] { 1, 2, 3 }, 3));

            static class Rec
            {
                public static int Run(int[] a, int depth) =>
                    a.Where(Gate(a, depth - 1)).Select(Map(a, depth - 1)).Sum();

                private static Func<int, bool> Gate(int[] a, int depth) =>
                    depth < 0 ? (x => true) : (x => x <= a.Length - Run(a, depth - 1) % 2);

                private static Func<int, int> Map(int[] a, int depth) =>
                    depth < 0 ? (x => x) : (x => x + Run(a, depth - 1) % 3);
            }
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void ChainNestedInALambdaOfTheSameChain()
    {
        var source = Header + """
            int[] a = { 1, 2, 3, 4, 5 };
            Console.WriteLine(a.Where(x => a.Where(y => y < x).Select(y => y * 2).Sum() > 2)
                .Select(x => a.Where(y => y > x).Count()).Sum());
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(8, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ChainWhoseSecondLinkArgumentAwaitsOnAnotherThreadBeforeTheTerminal()
    {
        var source = Header + """
            var ids = new HashSet<int>();
            var total = 0;
            foreach (var n in await Task.WhenAll(
                Enumerable.Range(0, 24).Select(i => Task.Run(() => Flow.Run(new[] { 1, 2, 3, 4, 5, 6 }, i)))))
            {
                total += n;
            }

            Console.WriteLine(total);

            static class Flow
            {
                public static async Task<int> Run(int[] a, int i) =>
                    a.Where(x => x > 1).Where(await Limit(i % 5)).Select(x => x + i).Sum();

                private static async Task<Func<int, bool>> Limit(int limit)
                {
                    await Task.Delay(1).ConfigureAwait(false);
                    return x => x != limit;
                }
            }
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void SameChainTwiceInOneExpressionAndSameSiteTwiceInSequence()
    {
        var source = Header + """
            int[] a = { 1, 2, 3, 4, 5 };
            Console.WriteLine(a.Where(x => x > 1).Select(x => x * 2).Sum()
                + a.Where(x => x > 1).Select(x => x * 2).Sum());
            Console.WriteLine(a.Where(x => x > a.Where(y => y > 2).Count()).Count());
            for (var i = 0; i < 3; i++)
            {
                Console.WriteLine(a.Where(x => x > i).Count());
            }
            """;

        Parity.Intercepted(source);
    }

    private const string SixteenThreads = """
        var arrays = new int[16][];
        for (var i = 0; i < 16; i++)
        {
            arrays[i] = new int[6];
            for (var k = 0; k < 6; k++)
            {
                arrays[i][k] = i + k;
            }
        }

        var totals = new long[16];
        var threads = new Thread[16];
        for (var t = 0; t < 16; t++)
        {
            var index = t;
            threads[t] = new Thread(() =>
            {
                long sum = 0;
                for (var k = 0; k < 20000; k++)
                {
                    sum += Site.Run(arrays[index], k);
                }

                totals[index] = sum;
            });
            threads[t].Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Console.WriteLine(string.Join(",", totals));

        static class Site
        {
            public static int Run(int[] a, int k) => a.Where(x => x % 3 != k % 3).Select(x => x + k).Sum();
        }
        """;

    [Fact]
    public void SixteenThreadsRunOneSiteManyTimes()
    {
        var source = Header + SixteenThreads;

        var result = Parity.Intercepted(source);

        Assert.Equal(3, Parity.InterceptorCount(result));
    }

    [Fact]
    public void SteadyStateChainReusesItsCarrierAndAllocatesNothing()
    {
        var source = Header + """
            int[] a = { 1, 2, 3, 4, 5 };
            for (var i = 0; i < 200; i++)
            {
                Site.Run(a, i);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 10000; i++)
            {
                Site.Run(a, i);
            }

            Console.WriteLine(GC.GetAllocatedBytesForCurrentThread() - before < 1000 ? "pooled" : "allocating");

            static class Site
            {
                public static int Run(int[] a, int k) => a.Where(x => x % 3 != 0).Select(x => x + 1).Sum() + k;
            }
            """;

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);

        Assert.Empty(generated.Diagnostics);
        Assert.Equal("allocating" + Environment.NewLine, classic.Output);
        Assert.Equal("pooled" + Environment.NewLine, generated.Output);
    }
}
