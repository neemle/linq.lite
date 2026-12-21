using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Investigation only (LINQ-303): collects the runtime GC events of this process with their time stamps.
internal sealed class ProbeListener : EventListener
{
    private readonly List<(long Ticks, string Text)> seen = [];

    public IReadOnlyList<string> Around(long ticks, int milliseconds)
    {
        var found = new List<string>();
        lock (seen)
        {
            foreach (var (when, text) in seen)
            {
                if (Math.Abs(when - ticks) < TimeSpan.TicksPerMillisecond * milliseconds)
                {
                    found.Add($"ev {(when - ticks) / 10} us {text}");
                }
            }
        }

        return found;
    }

    public int Count(string name, int field, string value)
    {
        System.Threading.Thread.Sleep(800);
        lock (seen)
        {
            return seen.Count(s => s.Text.StartsWith(name + " ", StringComparison.Ordinal)
                && s.Text[(name.Length + 1)..].Split(',')[field] == value);
        }
    }

    protected override void OnEventSourceCreated(EventSource source)
    {
        if (source.Name == "Microsoft-Windows-DotNETRuntime")
        {
            EnableEvents(source, EventLevel.Informational, (EventKeywords)0x1);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs data)
    {
        var payload = data.Payload is null ? string.Empty : string.Join(',', data.Payload);
        lock (seen)
        {
            seen.Add((data.TimeStamp.ToUniversalTime().Ticks, $"{data.EventName} {payload}"));
        }
    }
}
