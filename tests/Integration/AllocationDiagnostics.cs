using System.Globalization;
using System.Text;

namespace LinqLite.Integration.Tests;

internal static class AllocationDiagnostics
{
    private const long WindowTicks = 1_000_000;

    private const int EventsPerAllocation = 14;

    public static string Explain(string source)
    {
        using var log = new RuntimeEventLog();
        var measurement = Measurement.Of(Harness.Run(source));
        Thread.Sleep(1000);
        var events = log.Snapshot();
        var lines = measurement.Details.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var text = new StringBuilder("\nrun under the runtime event listener, " + events.Count + " events\n");
        foreach (var line in lines.Where(line => line.StartsWith("round", StringComparison.Ordinal)))
        {
            text.AppendLine(line);
        }

        foreach (var line in lines.Where(line => line.StartsWith("alloc", StringComparison.Ordinal)).Take(8))
        {
            Around(text, line, events);
        }

        return text.ToString();
    }

    private static bool Relevant(string text) =>
        !text.StartsWith("Method", StringComparison.Ordinal)
        || text.Contains("Neemle.LinqLite", StringComparison.Ordinal)
        || text.Contains("MethodNamespace=G,", StringComparison.Ordinal)
        || text.Contains("MethodNamespace=Calls", StringComparison.Ordinal);

    private static void Around(StringBuilder text, string line, IReadOnlyList<(long Ticks, string Text)> events)
    {
        var parts = line.Split(' ');
        var at = long.Parse(parts[2], CultureInfo.InvariantCulture);
        text.AppendLine(line);
        var near = events
            .Where(item => Math.Abs(item.Ticks - at) <= WindowTicks && Relevant(item.Text))
            .OrderBy(item => Math.Abs(item.Ticks - at));
        foreach (var item in near.Take(EventsPerAllocation).OrderBy(item => item.Ticks))
        {
            var delta = ((item.Ticks - at) / 10_000.0).ToString("F1", CultureInfo.InvariantCulture);
            text.AppendLine("    " + delta + " ms " + item.Text);
        }
    }
}
