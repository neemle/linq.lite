using System;
using System.Linq;
using System.Runtime;
using System.Threading;

namespace Neemle.LinqLite.Tools;

internal sealed class AllocProbeCommand : ICommand
{
    private static readonly int LohSize = int.Parse(
        Environment.GetEnvironmentVariable("PROBE_LOH") ?? "100000",
        System.Globalization.CultureInfo.InvariantCulture);

    private static object? keep;

    public string Name => "alloc-probe";

    public int Run(string[] args)
    {
        if (args.Length != 2 || !int.TryParse(args[1], out var iterations) || args[0] is not ("nothing" or "loh" or "small"))
        {
            Console.Error.WriteLine("usage: alloc-probe <nothing|loh|small> <iterations>");
            return 2;
        }

        using var listener = Environment.GetEnvironmentVariable("PROBE_LISTEN") == "1" ? new ProbeListener() : null;
        var deltas = new long[iterations];
        var collections = GC.CollectionCount(0);
        var found = new long[16];
        var drift = Probe(args[0], deltas, found);
        var anomalies = deltas.Where(d => d != 0).ToList();
        Console.WriteLine($"mode={Mode()} kind={args[0]} iterations={iterations} anomalies={anomalies.Count}"
            + $" collectionsDuring={GC.CollectionCount(0) - collections} drift={drift}"
            + $" outsideWindows={drift - anomalies.Sum()}");
        foreach (var group in anomalies.GroupBy(d => d).OrderBy(g => g.Key))
        {
            Console.WriteLine($"delta {group.Key} x{group.Count()}");
        }

        Dump(listener, found);
        return 0;
    }

    internal static string Mode()
    {
        var keys = GC.GetConfigurationVariables().Where(p => p.Key.Contains("Concurrent", StringComparison.OrdinalIgnoreCase)
            || p.Key.Contains("Server", StringComparison.OrdinalIgnoreCase));
        return string.Join(",", keys.Select(p => $"{p.Key}={p.Value}")) + $" isServer={GCSettings.IsServerGC}";
    }

    internal static long Work(string kind)
    {
        switch (kind)
        {
            case "loh":
                keep = new byte[LohSize];
                return LohSize + 24;
            case "small":
                keep = new object();
                return 24;
            default:
                return 0;
        }
    }

    private static long Probe(string kind, long[] deltas, long[] found)
    {
        var at = 0;
        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < deltas.Length; i++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var expected = Work(kind);
            var after = GC.GetAllocatedBytesForCurrentThread();
            deltas[i] = after - before - expected;
            if (deltas[i] != 0 && i > 0 && at < 12)
            {
                found[at++] = i;
                found[at++] = DateTime.UtcNow.Ticks;
                found[at++] = GC.CollectionCount(2);
                found[at++] = deltas[i];
            }
        }

        var end = GC.GetAllocatedBytesForCurrentThread();
        return end - start - (deltas.Length * Expected(kind));
    }

    private static long Expected(string kind)
    {
        return kind switch
        {
            "loh" => LohSize + 24,
            "small" => 24,
            _ => 0,
        };
    }

    private static void Dump(ProbeListener? listener, long[] found)
    {
        if (listener is not null)
        {
            Thread.Sleep(800);
        }

        for (var k = 0; k + 3 < found.Length && found[k + 1] != 0; k += 4)
        {
            Console.WriteLine($"anomaly i={found[k]} gc2={found[k + 2]} delta={found[k + 3]}");
            foreach (var line in listener?.Around(found[k + 1], 80) ?? [])
            {
                Console.WriteLine($"  {line}");
            }
        }
    }
}
