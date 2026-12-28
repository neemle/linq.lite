using Xunit;

namespace LinqLite.Integration.Tests;

// Threads of one process run every terminal form of the table at the same call sites at the same time, with lambdas
// that take a while, so a terminal loop that still touched the carrier after handing it back to the slot would meet
// another thread's chain: every answer is compared with the System.Linq answer computed before the threads start.
public sealed class SlotHammerEveryTerminalTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading;

        var items = new[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        var list = items.ToList();
        Func<int, int> f = x => Slow(x) + 1;
        Func<int, bool> p = x => Slow(x) % 3 != 0;
        Func<int, bool> q = x => Slow(x) > 1;
        Func<int, bool> r = x => Slow(x) == 4;
        const int Forms = 22;
        var expected = new string[Forms];
        for (var form = 0; form < Forms; form++) expected[form] = Linq(form, items, list, f, p, q, r);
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
                        try { got = Generated(form, items, list, f, p, q, r); }
                        catch (Exception e) { got = e.GetType().Name; }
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

        static string Show<T>(T value) => value is System.Collections.IEnumerable all and not string
            ? string.Join(",", all.Cast<object>())
            : value?.ToString() ?? "null";

        static string Generated(int form, int[] a, List<int> l, Func<int, int> f, Func<int, bool> p, Func<int, bool> q,
            Func<int, bool> r) => form switch
        {
            0 => Show(a.Where(p).Select(f).Count()),
            1 => Show(a.Select(f).Sum()),
            2 => Show(l.Where(p).ToList()),
            3 => Show(a.Where(p).Select(f).ToArray()),
            4 => Show(l.Select(f).ToArray()),
            5 => Show(a.Select(f).Where(p).Count(q)),
            6 => Show(l.Where(p).Any(q)),
            7 => Show(a.Select(f).All(q)),
            8 => Show(l.Select(f).Any()),
            9 => Show(a.Where(p).First()),
            10 => Show(l.Where(p).FirstOrDefault()),
            11 => Show(a.Select(f).Last()),
            12 => Show(l.Where(p).LastOrDefault()),
            13 => Show(a.Select(f).First(q)),
            14 => Show(l.Select(f).FirstOrDefault(q)),
            15 => Show(a.Where(p).Last(q)),
            16 => Show(l.Select(f).LastOrDefault(q)),
            17 => Show(a.Select(f).Single(r)),
            18 => Show(l.Where(p).SingleOrDefault(r)),
            19 => Show(a.Select(f).ElementAt(2)),
            20 => Show(l.Where(p).ElementAtOrDefault(20)),
            _ => Show(a.Select(f).Contains(5)),
        };

        static string Linq(int form, int[] a, List<int> l, Func<int, int> f, Func<int, bool> p, Func<int, bool> q,
            Func<int, bool> r) => form switch
        {
            0 => Show(Enumerable.Count(Enumerable.Select(Enumerable.Where(a, p), f))),
            1 => Show(Enumerable.Sum(Enumerable.Select(a, f))),
            2 => Show(Enumerable.ToList(Enumerable.Where(l, p))),
            3 => Show(Enumerable.ToArray(Enumerable.Select(Enumerable.Where(a, p), f))),
            4 => Show(Enumerable.ToArray(Enumerable.Select(l, f))),
            5 => Show(Enumerable.Count(Enumerable.Where(Enumerable.Select(a, f), p), q)),
            6 => Show(Enumerable.Any(Enumerable.Where(l, p), q)),
            7 => Show(Enumerable.All(Enumerable.Select(a, f), q)),
            8 => Show(Enumerable.Any(Enumerable.Select(l, f))),
            9 => Show(Enumerable.First(Enumerable.Where(a, p))),
            10 => Show(Enumerable.FirstOrDefault(Enumerable.Where(l, p))),
            11 => Show(Enumerable.Last(Enumerable.Select(a, f))),
            12 => Show(Enumerable.LastOrDefault(Enumerable.Where(l, p))),
            13 => Show(Enumerable.First(Enumerable.Select(a, f), q)),
            14 => Show(Enumerable.FirstOrDefault(Enumerable.Select(l, f), q)),
            15 => Show(Enumerable.Last(Enumerable.Where(a, p), q)),
            16 => Show(Enumerable.LastOrDefault(Enumerable.Select(l, f), q)),
            17 => Show(Enumerable.Single(Enumerable.Select(a, f), r)),
            18 => Show(Enumerable.SingleOrDefault(Enumerable.Where(l, p), r)),
            19 => Show(Enumerable.ElementAt(Enumerable.Select(a, f), 2)),
            20 => Show(Enumerable.ElementAtOrDefault(Enumerable.Where(l, p), 20)),
            _ => Show(Enumerable.Contains(Enumerable.Select(a, f), 5)),
        };
        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:DynamicCodeSupport=false")]
    public void EveryTerminalFormAnswersAsSystemLinqWhileThreadsRunTheSameSitesAtOnce(params string[] properties)
    {
        var result = AllocationConsumer.Run(Program, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        Assert.Equal("all equal", result.Output.Trim());
    }
}
