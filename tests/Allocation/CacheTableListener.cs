using System.Diagnostics.Tracing;
using System.Globalization;
using Xunit;

[assembly: AssemblyFixture(typeof(LinqLite.Integration.Tests.CacheTableListener))]

namespace LinqLite.Integration.Tests;

public sealed class CacheTableListener : EventListener
{
    private const long Keywords = 0x1 | 0x8;

    private static readonly HashSet<long> TableSizes = [24624, 49200, 98352, 196656];

    private readonly object gate = new();

    private readonly Dictionary<string, int> unloads = [];

    private readonly Dictionary<long, int> sizes = [];

    private int tableTicks;

    private int ticks;

    protected override void OnEventSourceCreated(EventSource source)
    {
        if (source.Name == "Microsoft-Windows-DotNETRuntime")
        {
            EnableEvents(source, EventLevel.Verbose, (EventKeywords)Keywords);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs data)
    {
        lock (gate)
        {
            var name = data.EventName ?? string.Empty;
            if (name.Contains("Unload", StringComparison.Ordinal))
            {
                unloads[name] = unloads.GetValueOrDefault(name) + 1;
            }
            else if (name.StartsWith("GCAllocationTick", StringComparison.Ordinal))
            {
                ticks++;
                var type = Payload(data, "TypeName");
                var size = Payload(data, "ObjectSize");
                if (type == "System.Int32[]" && long.TryParse(size, CultureInfo.InvariantCulture, out var bytes) && TableSizes.Contains(bytes))
                {
                    tableTicks++;
                    sizes[bytes] = sizes.GetValueOrDefault(bytes) + 1;
                }
            }
        }
    }

    public override void Dispose()
    {
        string summary;
        lock (gate)
        {
            summary = "allocation process: collectible unload events "
                + (unloads.Count == 0 ? "none" : string.Join(", ", unloads.Select(pair => pair.Key + "=" + pair.Value)))
                + "; cast cache table sizes seen as Int32[] ticks " + string.Join(" ", sizes.OrderBy(pair => pair.Key).Select(pair => pair.Key + "x" + pair.Value)) + "; allocation ticks " + ticks + "; Int32[] ticks of a cast cache table size " + tableTicks;
        }

        var path = Environment.GetEnvironmentVariable("ALLOC_DIAG_FILE");
        if (!string.IsNullOrEmpty(path))
        {
            File.AppendAllText(path, summary + Environment.NewLine);
        }

        base.Dispose();
    }

    private static string Payload(EventWrittenEventArgs data, string name)
    {
        var index = data.PayloadNames?.IndexOf(name) ?? -1;
        return index < 0 || data.Payload is null ? string.Empty : Convert.ToString(data.Payload[index], CultureInfo.InvariantCulture) ?? string.Empty;
    }
}
