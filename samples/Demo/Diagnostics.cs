using System.Runtime;
using System.Text;

// Investigation only (LINQ-303): context lines for an allocating call; not part of the product demo contract.
static class Diagnostics
{
    static readonly List<string> Lines = [];
    static int events;
    static byte[]? Kept;

    public static void Mode()
    {
        var text = new StringBuilder("mode");
        try
        {
            foreach (var pair in GC.GetConfigurationVariables())
            {
                if (pair.Key.Contains("Concurrent", StringComparison.OrdinalIgnoreCase)
                    || pair.Key.Contains("Server", StringComparison.OrdinalIgnoreCase))
                    text.Append(' ').Append(pair.Key).Append('=').Append(pair.Value);
            }
        }
        catch (Exception failure)
        {
            text.Append(" GetConfigurationVariables=").Append(failure.GetType().Name);
        }
        text.Append(" isServerGC=").Append(GCSettings.IsServerGC);
        text.Append(" appContextConcurrent=").Append(AppContext.GetData("System.GC.Concurrent") ?? "null");
        text.Append(" listener=").Append(Listener.Active);
        Console.Error.WriteLine(text.ToString());
    }

    // Another thread allocates large arrays so that generation 2 collections (background ones when concurrent GC is on)
    // run during the measured windows of this thread; this thread itself allocates nothing in a window.
    public static void Pressure()
    {
        if (Environment.GetEnvironmentVariable("DEMO_PRESSURE_LOH") == "1")
        {
            Kept = new byte[80_000_000];
            return;
        }

        var thread = new Thread(() =>
        {
            while (true)
            {
                Kept = new byte[200_000];
                Thread.Sleep(1);
            }
        }) { IsBackground = true };
        thread.Start();
    }

    public static void Event(string scenario, long bytes, int round, int call)
    {
        var now = DateTime.UtcNow.Ticks;
        events++;
        Lines.Add($"ctx {scenario} bytes={bytes} round={round} call={call} gc0={GC.CollectionCount(0)}"
            + $" gc1={GC.CollectionCount(1)} gc2={GC.CollectionCount(2)} total={GC.GetTotalAllocatedBytes(false)}"
            + $" tid={Environment.CurrentManagedThreadId} utcTicks={now}");
        if (events <= 20) Lines.AddRange(Listener.Around(now));
    }

    public static void Flush()
    {
        foreach (var line in Lines) Console.Error.WriteLine(line);
        Console.Error.WriteLine($"events {events} collections {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}");
        if (Listener.Active) { Thread.Sleep(700); Console.Error.WriteLine("gc " + Listener.Summary()); }
    }
}
