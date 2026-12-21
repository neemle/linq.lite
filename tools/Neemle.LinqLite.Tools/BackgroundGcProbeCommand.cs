using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Neemle.LinqLite.Tools;

// Every round allocates one large array (which makes the next collections generation 2 ones, background ones when
// concurrent GC is on), then reads the thread allocation counter around fixed work while they run. Kind idle first
// allocates a random number of small objects so that the thread holds an unused part of its allocation context, and
// then reads around a call that allocates nothing.
internal sealed class BackgroundGcProbeCommand : ICommand
{
    private static byte[]? large;
    private static object? small;
    private static byte[]? scratch;

    public string Name => "bgc-probe";

    public int Run(string[] args)
    {
        if (args.Length != 3 || !int.TryParse(args[1], out var rounds) || !int.TryParse(args[2], out var calls)
            || args[0] is not ("small" or "idle" or "loh"))
        {
            Console.Error.WriteLine("usage: bgc-probe <small|idle|loh> <rounds> <calls per round>");
            return 2;
        }

        using var listener = Environment.GetEnvironmentVariable("PROBE_LISTEN") == "1" ? new ProbeListener() : null;
        var found = new List<(int Round, long Delta)>();
        var deltas = new long[calls];
        var random = new Random(7);
        for (var round = 0; round < rounds; round++)
        {
            large = new byte[80_000_000];
            Window(args[0], deltas, random.Next(1, 300));
            found.AddRange(deltas.Where(d => d != 0).Select(d => (round, d)));
        }

        Report(args[0], rounds, found, listener);
        return 0;
    }

    private static long Expected(string kind)
    {
        return kind switch
        {
            "small" => 24,
            "loh" => 100_024,
            _ => 0,
        };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long Spin(long x)
    {
        return (x * 31) ^ (x >> 3);
    }

    private static void Window(string kind, long[] deltas, int objects)
    {
        for (var k = 0; k < objects; k++)
        {
            small = new object();
        }

        long sink = 0;
        for (var i = 0; i < deltas.Length; i++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            if (kind == "small")
            {
                small = new object();
            }
            else if (kind == "loh")
            {
                scratch = new byte[100_000];
            }
            else
            {
                sink += Spin(i);
            }

            deltas[i] = GC.GetAllocatedBytesForCurrentThread() - before - Expected(kind);
        }

        GC.KeepAlive(sink);
    }

    private static void Report(string kind, int rounds, List<(int Round, long Delta)> found, ProbeListener? listener)
    {
        var rows = found.Where(f => f.Round > 0).ToList();
        var roundsWith = rows.Select(r => r.Round).Distinct().Count();
        var values = rows.Select(r => r.Delta).OrderBy(d => d).Take(60);
        Console.WriteLine($"mode={AllocProbeCommand.Mode()} kind={kind} rounds={rounds}"
            + $" roundsWithAnomaly={roundsWith} anomalies={rows.Count}"
            + $" background={listener?.Count("GCStart_V2", 3, "1")} blocking={listener?.Count("GCStart_V2", 3, "0")}"
            + $" prepSuspensions={listener?.Count("GCSuspendEEBegin_V1", 0, "6")}");
        Console.WriteLine("deltas " + string.Join(" ", values));
    }
}
