using Xunit;

namespace LinqLite.Integration.Tests;

// Threads of one process run the Min and Max forms at the same call sites at the same time, with lambdas that take a
// while, so a terminal loop that still touched the carrier after handing it back to the slot would meet another
// thread's chain: every answer, and every exception, is compared with the System.Linq one computed before the threads
// start.
public sealed class MinMaxHammerTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading;

        var items = new[] { 4, 2, 9, 1, 7, 3, 8, 6 };
        var list = items.ToList();
        Func<int, int> f = x => Slow(x) + 1;
        Func<int, bool> p = x => Slow(x) % 3 != 0;
        Func<int, bool> q = x => Slow(x) > 1;
        Func<int, bool> none = x => Slow(x) < 0;
        const int Forms = 14;
        var expected = new string[Forms];
        for (var form = 0; form < Forms; form++)
        {
            try { expected[form] = Linq(form, items, list, f, p, q, none); }
            catch (Exception e) { expected[form] = e.GetType().Name + " " + e.Message; }
        }

        var wrong = new List<string>();
        var threads = new Thread[8];
        for (var t = 0; t < threads.Length; t++)
        {
            threads[t] = new Thread(() =>
            {
                for (var round = 0; round < 400; round++)
                {
                    for (var form = 0; form < Forms; form++)
                    {
                        string got;
                        try { got = Generated(form, items, list, f, p, q, none); }
                        catch (Exception e) { got = e.GetType().Name + " " + e.Message; }
                        if (got == expected[form]) continue;
                        lock (wrong) wrong.Add(form + ": " + got + " against " + expected[form]);
                    }
                }
            });
        }

        foreach (var thread in threads) thread.Start();
        foreach (var thread in threads) thread.Join();
        Console.WriteLine(wrong.Count == 0 ? "all equal" : string.Join(Environment.NewLine, wrong.Take(10)));

        static int Slow(int x)
        {
            var value = x;
            for (var i = 0; i < 30; i++) value = (value * 31 + i) % 1009;
            return value < 0 ? -1 : x;
        }

        static string Show(int value) => value.ToString();

        static string Generated(int form, int[] a, List<int> l, Func<int, int> f, Func<int, bool> p, Func<int, bool> q,
            Func<int, bool> none) => form switch
        {
            0 => Show(a.Where(p).Select(f).Min()),
            1 => Show(a.Where(p).Select(f).Max()),
            2 => Show(l.Select(f).Min()),
            3 => Show(l.Where(p).Select(f).Max()),
            4 => Show(a.Select(f).Where(q).Min()),
            5 => Show(l.Select(f).Where(q).Max()),
            6 => Show(a.Where(none).Select(f).Min()),
            7 => Show(l.Select(f).Where(none).Max()),
            8 => Show(Generic.Min(a, f)),
            9 => Show(Generic.Max(l, f)),
            10 => Show(Generic.Min(new int[0], f)),
            11 => Show(Generic.Max(new List<int>(), f)),
            12 => Show(a.Where(none).Select(f).Max()),
            _ => Show(l.Select(f).Where(none).Min()),
        };

        static string Linq(int form, int[] a, List<int> l, Func<int, int> f, Func<int, bool> p, Func<int, bool> q,
            Func<int, bool> none) => form switch
        {
            0 => Show(Enumerable.Min(Enumerable.Select(Enumerable.Where(a, p), f))),
            1 => Show(Enumerable.Max(Enumerable.Select(Enumerable.Where(a, p), f))),
            2 => Show(Enumerable.Min(Enumerable.Select(l, f))),
            3 => Show(Enumerable.Max(Enumerable.Select(Enumerable.Where(l, p), f))),
            4 => Show(Enumerable.Min(Enumerable.Where(Enumerable.Select(a, f), q))),
            5 => Show(Enumerable.Max(Enumerable.Where(Enumerable.Select(l, f), q))),
            6 => Show(Enumerable.Min(Enumerable.Select(Enumerable.Where(a, none), f))),
            7 => Show(Enumerable.Max(Enumerable.Where(Enumerable.Select(l, f), none))),
            8 => Show(Enumerable.Min(Enumerable.Select(a, f))),
            9 => Show(Enumerable.Max(Enumerable.Select(l, f))),
            10 => Show(Enumerable.Min(Enumerable.Select(new int[0], f))),
            11 => Show(Enumerable.Max(Enumerable.Select(new List<int>(), f))),
            12 => Show(Enumerable.Max(Enumerable.Select(Enumerable.Where(a, none), f))),
            _ => Show(Enumerable.Min(Enumerable.Where(Enumerable.Select(l, f), none))),
        };

        static class Generic
        {
            public static int Min<T>(T[] a, Func<T, int> f) => a.Select(f).Min();

            public static int Max<T>(List<T> l, Func<T, int> f) => l.Select(f).Max();
        }
        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Release")]
    public void EveryMinAndMaxFormAnswersAsSystemLinqWhileThreadsRunTheSameSitesAtOnce(params string[] properties)
    {
        var result = AllocationConsumer.Run(Program, properties);

        TestContext.Current.TestOutputHelper?.WriteLine(result.BuildLog + result.Output);
        Assert.Equal(0, result.ExitCode);
        Assert.NotEmpty(result.GeneratedFiles);
        Assert.True(result.Output.Trim() == "all equal");
    }
}
