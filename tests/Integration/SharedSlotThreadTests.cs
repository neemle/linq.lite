using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SharedSlotThreadTests
{
    private const string Concurrent = """
        using System;
        using System.Linq;
        using System.Threading;

        var totals = new long[8];
        var threads = new Thread[8];
        using var start = new Barrier(8);
        for (var t = 0; t < 8; t++)
        {
            var index = t;
            var items = Enumerable.Range(t, 6).ToArray();
            threads[t] = new Thread(() =>
            {
                start.SignalAndWait();
                long sum = 0;
                for (var k = 0; k < 20000; k++)
                {
                    sum += index % 2 == 0 ? Site.First(items, k) : Site.Second(items, k);
                    sum += k % 2 == 0 ? Site.First(items, k) : Site.Second(items, k);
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
            public static int First(int[] a, int k) => a.Where(x => x % 3 != k % 3).Select(x => x + k).Sum();

            public static int Second(int[] a, int k) => a.Where(x => x % 2 != k % 2).Select(x => x * 2).Sum();
        }
        """;

    private const string Hop = """
        using System;
        using System.Linq;
        using System.Reflection;
        using System.Runtime.CompilerServices;
        using System.Threading;
        using System.Threading.Tasks;

        int[] a = { 1, 2, 3, 4, 5 };
        var caller = Environment.CurrentManagedThreadId;
        Flow.Home = caller;
        Console.WriteLine(Flow.First(a));
        Console.WriteLine(Flow.Second(a));
        var (count, other, heldThere) = Flow.Hopping(a).GetAwaiter().GetResult();
        Console.WriteLine(count);
        Console.WriteLine("hopped " + (other != caller));
        Console.WriteLine("there " + heldThere);
        Console.WriteLine("here " + Flow.Held());
        var results = new int[2];
        var threads = new Thread[2];
        for (var t = 0; t < 2; t++)
        {
            var index = t;
            threads[t] = new Thread(() =>
            {
                for (var k = 0; k < 2000; k++)
                {
                    results[index] += Flow.Hopping(a).GetAwaiter().GetResult().Item1 + Flow.Second(a);
                }
            });
            threads[t].Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Console.WriteLine(results[0] + " " + results[1]);

        static class Flow
        {
            public static int Home;

            public static int First(int[] a) => a.Where(x => x > 1).Where(x => x < 5).Count();

            public static int Second(int[] a) => a.Where(x => x > 2).Where(x => x < 4).Count();

            public static async Task<(int, int, string)> Hopping(int[] a)
            {
                var count = a.Where(x => x > 0).Where(await new Onto(x => x > 3)).Count();
                return (count, Environment.CurrentManagedThreadId, Held());
            }

            public static string Held()
            {
                var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var slots = typeof(Flow).Assembly.GetTypes().SelectMany(t => t.GetFields(flags))
                    .Where(f => f.Name.StartsWith("s_free")
                        && f.Name.EndsWith("" + (Environment.CurrentManagedThreadId & 7)))
                    .OrderBy(f => f.Name);
                return string.Join(" ", slots.Select(f => f.GetValue(null) is null ? "-" : "held"));
            }
        }

        readonly struct Onto(Func<int, bool> value) : INotifyCompletion
        {
            public Onto GetAwaiter() => this;

            public bool IsCompleted => false;

            public void OnCompleted(Action continuation)
            {
                Thread thread;
                do thread = new Thread(() => continuation());
                while ((thread.ManagedThreadId & 7) == (Flow.Home & 7));
                thread.Start();
            }

            public Func<int, bool> GetResult() => value;
        }
        """;

    [Fact]
    public void SitesOfOneShapeRunOnSeveralThreadsAtOnceAnswerAsSystemLinq()
    {
        var result = Parity.Intercepted(Concurrent);

        Assert.Null(result.Failure);
        Assert.Single(result.GeneratedSources);
    }

    [Fact]
    public void AChainThatHopsBetweenThreadsLeavesItsFreeObjectInTheStripeOfTheThreadThatEndsIt()
    {
        var classic = Harness.Classic(Hop);

        var generated = Harness.Run(Hop);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Single(generated.GeneratedSources);
        var lines = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(Answers(classic.Output), Answers(generated.Output));
        Assert.Equal("hopped True", lines[3]);
        Assert.Equal(1, lines[4].Split(' ').Count(word => word == "held"));
        Assert.Equal(["-", "held", "held"], lines[5].Split(' ').Skip(1).Order(StringComparer.Ordinal));
    }

    private static string[] Answers(string output) =>
        [.. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith("there", StringComparison.Ordinal))
            .Where(line => !line.StartsWith("here", StringComparison.Ordinal))];
}
