using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AggregateHammerTests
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
        Func<int, int, int> g = (t, x) => Slow(t % 97) * 31 + Slow(x);
        Func<int, int> r = t => Slow(t % 97) + 1;
        const int Forms = 16;
        var expected = new string[Forms];
        for (var form = 0; form < Forms; form++)
        {
            try { expected[form] = Linq(form, items, list, f, p, q, none, g, r); }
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
                        try { got = Generated(form, items, list, f, p, q, none, g, r); }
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
            Func<int, bool> none, Func<int, int, int> g, Func<int, int> r) => form switch
        {
            0 => Show(a.Where(p).Aggregate(g)),
            1 => Show(a.Where(p).Select(f).Aggregate(100, g)),
            2 => Show(l.Select(f).Aggregate(g)),
            3 => Show(l.Where(p).Select(f).Aggregate(100, g, r)),
            4 => Show(a.Select(f).Where(q).Aggregate(g)),
            5 => Show(l.Select(f).Where(q).Aggregate(100, g, r)),
            6 => Show(a.Where(none).Select(f).Aggregate(g)),
            7 => Show(l.Select(f).Where(none).Aggregate(100, g)),
            8 => Show(Generic.Fold(a, f, g)),
            9 => Show(Generic.Seeded(a, f, g)),
            10 => Show(Generic.Selected(l, f, g, r)),
            11 => Show(Generic.Kept(a, p, g)),
            12 => Show(Generic.Kept(a, none, g)),
            13 => Show(Generic.Fold(new int[0], f, g)),
            14 => Show(Generic.Seeded(new int[0], f, g)),
            _ => Show(Generic.Selected(new List<int>(), f, g, r)),
        };

        static string Linq(int form, int[] a, List<int> l, Func<int, int> f, Func<int, bool> p, Func<int, bool> q,
            Func<int, bool> none, Func<int, int, int> g, Func<int, int> r) => form switch
        {
            0 => Show(Enumerable.Aggregate(Enumerable.Where(a, p), g)),
            1 => Show(Enumerable.Aggregate(Enumerable.Select(Enumerable.Where(a, p), f), 100, g)),
            2 => Show(Enumerable.Aggregate(Enumerable.Select(l, f), g)),
            3 => Show(Enumerable.Aggregate(Enumerable.Select(Enumerable.Where(l, p), f), 100, g, r)),
            4 => Show(Enumerable.Aggregate(Enumerable.Where(Enumerable.Select(a, f), q), g)),
            5 => Show(Enumerable.Aggregate(Enumerable.Where(Enumerable.Select(l, f), q), 100, g, r)),
            6 => Show(Enumerable.Aggregate(Enumerable.Select(Enumerable.Where(a, none), f), g)),
            7 => Show(Enumerable.Aggregate(Enumerable.Where(Enumerable.Select(l, f), none), 100, g)),
            8 => Show(Enumerable.Aggregate(Enumerable.Select(a, f), g)),
            9 => Show(Enumerable.Aggregate(Enumerable.Select(a, f), 100, g)),
            10 => Show(Enumerable.Aggregate(Enumerable.Select(l, f), 100, g, r)),
            11 => Show(Enumerable.Aggregate(Enumerable.Where(a, p), 100, g)),
            12 => Show(Enumerable.Aggregate(Enumerable.Where(a, none), 100, g)),
            13 => Show(Enumerable.Aggregate(Enumerable.Select(new int[0], f), g)),
            14 => Show(Enumerable.Aggregate(Enumerable.Select(new int[0], f), 100, g)),
            _ => Show(Enumerable.Aggregate(Enumerable.Select(new List<int>(), f), 100, g, r)),
        };

        static class Generic
        {
            public static int Fold<T>(T[] a, Func<T, int> f, Func<int, int, int> g) => a.Select(f).Aggregate(g);

            public static int Seeded<T>(T[] a, Func<T, int> f, Func<int, int, int> g) => a.Select(f).Aggregate(100, g);

            public static int Selected<T>(List<T> l, Func<T, int> f, Func<int, int, int> g, Func<int, int> r) =>
                l.Select(f).Aggregate(100, g, r);

            public static int Kept<T>(T[] a, Func<T, bool> p, Func<int, T, int> g) => a.Where(p).Aggregate(100, g);
        }
        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Release")]
    public void EveryAggregateFormAnswersAsSystemLinqWhileThreadsRunTheSameSitesAtOnce(params string[] properties)
    {
        var result = AllocationConsumer.Run(Program, properties);

        TestContext.Current.TestOutputHelper?.WriteLine(result.BuildLog + result.Output);
        Assert.Equal(0, result.ExitCode);
        Assert.NotEmpty(result.GeneratedFiles);
        Assert.True(result.Output.Trim() == "all equal");
    }
}
