using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// Threads of one process run the same call site in a loop, with and without work between the calls: a carrier slot
// that bounced between threads would allocate a carrier at every call or answer wrongly. The bytes are asserted, the
// nanoseconds per chain of both sides are printed for the reader of the run and are gated by the measure scripts.
public sealed class SlotHammerAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.Globalization;
        using System.Linq;
        using System.Threading;

        var items = new[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        var f = (Func<int, int>)(x => x + 1);
        var p = (Func<int, bool>)(x => x % 3 != 0);
        var expectedSelect = Sum(Enumerable.ToArray(Enumerable.Select(items, f)));
        var expectedWhere = Enumerable.ToList(Enumerable.Where(items, p)).Sum();
        var expectedSw = Sum(Enumerable.ToArray(Enumerable.Where(Enumerable.Select(items, f), p)));
        var cases = new (string Name, Func<int> Generated, Func<int> Linq, int Expected)[]
        {
            ("select-toarray", () => Sum(Sites.Select(items, f)),
                () => Sum(Enumerable.ToArray(Enumerable.Select(items, f))), expectedSelect),
            ("where-tolist", () => Sites.Where(items, p).Sum(),
                () => Enumerable.ToList(Enumerable.Where(items, p)).Sum(), expectedWhere),
            ("select-where-toarray", () => Sum(Sites.SelectWhere(items, f, p)),
                () => Sum(Enumerable.ToArray(Enumerable.Where(Enumerable.Select(items, f), p))), expectedSw),
            ("generic-select-toarray", () => Sum(Sites.Generic(items, f)),
                () => Sum(Enumerable.ToArray(Enumerable.Select(items, f))), expectedSelect),
        };
        const int Iterations = 60000;
        foreach (var (name, generated, linq, expected) in cases)
        {
            foreach (var filler in new[] { 0, 40 })
            {
                foreach (var threads in new[] { 1, 2, 4, 8, 16 })
                {
                    var gen = Best(() => Hammer(generated, expected, threads, filler, Iterations));
                    var lin = Best(() => Hammer(linq, expected, threads, filler, Iterations));
                    Console.WriteLine(string.Join('|', "row", name, threads, filler,
                        gen.Ns.ToString("F1", CultureInfo.InvariantCulture),
                        gen.Bytes.ToString("F2", CultureInfo.InvariantCulture),
                        lin.Ns.ToString("F1", CultureInfo.InvariantCulture),
                        lin.Bytes.ToString("F2", CultureInfo.InvariantCulture)));
                }
            }

            var cold = Fresh(generated, expected);
            var cold2 = Fresh(linq, expected);
            Console.WriteLine(string.Join('|', "fresh", name, cold.First, cold.Later, cold2.First, cold2.Later));
        }

        static int Sum(int[] values)
        {
            var sum = 0;
            foreach (var value in values) sum += value;
            return sum;
        }

        static (double Ns, double Bytes) Best(Func<(double Ns, double Bytes)> run)
        {
            var rounds = new List<(double Ns, double Bytes)>();
            for (var round = 0; round < 3; round++) rounds.Add(run());
            return (rounds.Select(r => r.Ns).Order().ElementAt(1), rounds.Select(r => r.Bytes).Max());
        }

        static (double Ns, double Bytes) Hammer(Func<int> body, int expected, int threads, int filler, int iterations)
        {
            using var start = new Barrier(threads + 1);
            var bytes = new long[threads];
            var wrong = 0;
            var workers = new Thread[threads];
            for (var t = 0; t < threads; t++)
            {
                var index = t;
                workers[t] = new Thread(() =>
                {
                    for (var warm = 0; warm < 200; warm++) body();
                    start.SignalAndWait();
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    var work = 0;
                    for (var i = 0; i < iterations; i++)
                    {
                        if (body() != expected) Interlocked.Increment(ref wrong);
                        for (var k = 0; k < filler; k++) work += k ^ i;
                    }

                    bytes[index] = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (work == 1) Console.Write(string.Empty);
                    start.SignalAndWait();
                });
                workers[t].Start();
            }

            start.SignalAndWait();
            var clock = Stopwatch.StartNew();
            start.SignalAndWait();
            clock.Stop();
            foreach (var worker in workers) worker.Join();
            if (wrong != 0) throw new InvalidOperationException("wrong result " + wrong);
            return (clock.Elapsed.TotalNanoseconds / iterations, bytes.Sum() / (double)(iterations * threads));
        }

        static (long First, long Later) Fresh(Func<int> body, int expected)
        {
            long first = 0, later = 0;
            var worker = new Thread(() =>
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                if (body() != expected) throw new InvalidOperationException("wrong result");
                first = GC.GetAllocatedBytesForCurrentThread() - before;
                before = GC.GetAllocatedBytesForCurrentThread();
                if (body() != expected) throw new InvalidOperationException("wrong result");
                later = GC.GetAllocatedBytesForCurrentThread() - before;
            });
            worker.Start();
            worker.Join();
            return (first, later);
        }

        static class Sites
        {
            public static int[] Select(int[] a, Func<int, int> f) => a.Select(f).ToArray();

            public static List<int> Where(int[] a, Func<int, bool> p) => a.Where(p).ToList();

            public static int[] SelectWhere(int[] a, Func<int, int> f, Func<int, bool> p) =>
                a.Select(f).Where(p).ToArray();

            public static T[] Generic<T>(T[] a, Func<T, T> f) => a.Select(f).ToArray();
        }
        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    public void ThreadsOnOneSiteAllocateNoMoreThanSystemLinqAtEveryCountAndAFreshThreadPaysNoTableGrowth(
        params string[] properties)
    {
        var result = AllocationConsumer.Run(Program, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var rows = lines.Where(parts => parts[0] == "row").ToArray();
        Assert.NotEmpty(rows);
        var over = rows.Where(parts => Number(parts[5]) > Number(parts[7])).Select(parts => string.Join('|', parts));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
        var fresh = lines.Where(parts => parts[0] == "fresh").ToArray();
        Assert.NotEmpty(fresh);
        var late = fresh.Where(parts => Number(parts[2]) > Number(parts[4]) || Number(parts[2]) > Number(parts[3]) + 32)
            .Select(parts => string.Join('|', parts));
        Assert.True(!late.Any(), string.Join(Environment.NewLine, late));
    }

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);
}
