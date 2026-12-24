using System.Diagnostics;
using System.Globalization;

// The --time mode: each line of standard input names a scenario and is answered with "<name> <nanoseconds per call>",
// the median of the batches of one sample. The time-compare command of the tools drives it, on CI workers only.
static class Timing
{
    private const int Batches = 5;

    private const int WarmCalls = 16;

    private static readonly TimeSpan BatchFloor = TimeSpan.FromMilliseconds(1);

    public static int Serve(Scenario[] scenarios)
    {
        var byName = new Dictionary<string, Scenario>(StringComparer.Ordinal);
        foreach (var scenario in scenarios) byName.Add(scenario.Name, scenario);
        long sink = 0;
        while (Console.ReadLine() is { } name)
        {
            if (!byName.TryGetValue(name, out var found))
            {
                Console.Error.WriteLine($"unknown scenario: {name}");
                return 2;
            }

            var nanoseconds = Sample(found, ref sink).ToString("R", CultureInfo.InvariantCulture);
            Console.WriteLine($"{name} {nanoseconds}");
        }

        GC.KeepAlive(sink);
        return 0;
    }

    private static double Sample(Scenario scenario, ref long sink)
    {
        Batch(scenario, WarmCalls, ref sink);
        var calls = 1;
        while (Batch(scenario, calls, ref sink) < BatchFloor) calls *= 2;
        var taken = new double[Batches];
        for (var i = 0; i < Batches; i++) taken[i] = Batch(scenario, calls, ref sink).TotalNanoseconds / calls;
        Array.Sort(taken);
        return taken[Batches / 2];
    }

    // The delegate is called from the loop itself, so the harness adds as little as it can to both sides.
    private static TimeSpan Batch(Scenario scenario, int calls, ref long sink)
    {
        var start = Stopwatch.GetTimestamp();
        if (scenario.Items is { } items)
        {
            for (var i = 0; i < calls; i++) sink += items().Count;
        }
        else if (scenario.Elements is { } elements)
        {
            for (var i = 0; i < calls; i++) sink += elements().Length;
        }
        else
        {
            var value = scenario.Value!;
            for (var i = 0; i < calls; i++) sink += value();
        }

        return Stopwatch.GetElapsedTime(start);
    }
}
