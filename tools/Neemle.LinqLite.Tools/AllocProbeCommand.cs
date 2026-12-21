using System;
using System.Linq;
using System.Runtime;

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

        var deltas = new long[iterations];
        var collections = GC.CollectionCount(0);
        Probe(args[0], deltas);
        var anomalies = deltas.Where(d => d != 0).ToList();
        Console.WriteLine($"mode={Mode()} kind={args[0]} iterations={iterations} anomalies={anomalies.Count}"
            + $" collectionsDuring={GC.CollectionCount(0) - collections}");
        foreach (var group in anomalies.GroupBy(d => d).OrderBy(g => g.Key))
        {
            Console.WriteLine($"delta {group.Key} x{group.Count()}");
        }

        return 0;
    }

    private static string Mode()
    {
        var keys = GC.GetConfigurationVariables().Where(p => p.Key.Contains("Concurrent", StringComparison.OrdinalIgnoreCase)
            || p.Key.Contains("Server", StringComparison.OrdinalIgnoreCase));
        return string.Join(",", keys.Select(p => $"{p.Key}={p.Value}")) + $" isServer={GCSettings.IsServerGC}";
    }

    private static void Probe(string kind, long[] deltas)
    {
        for (var i = 0; i < deltas.Length; i++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var expected = Work(kind);
            var after = GC.GetAllocatedBytesForCurrentThread();
            deltas[i] = after - before - expected;
        }
    }

    private static long Work(string kind)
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
}
