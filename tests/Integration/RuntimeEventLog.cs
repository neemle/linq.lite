using System.Diagnostics.Tracing;

namespace LinqLite.Integration.Tests;

internal sealed class RuntimeEventLog : EventListener
{
    private const long Keywords = 0x1 | 0x8 | 0x10 | 0x1000 | 0x8000 | 0x10000 | 0x10000000000;

    private readonly List<(long Ticks, string Text)> events = [];

    public IReadOnlyList<(long Ticks, string Text)> Snapshot()
    {
        lock (events)
        {
            return [.. events];
        }
    }

    protected override void OnEventSourceCreated(EventSource source)
    {
        if (source.Name == "Microsoft-Windows-DotNETRuntime")
        {
            EnableEvents(source, EventLevel.Verbose, (EventKeywords)Keywords);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs data)
    {
        var payload = string.Join(
            ",",
            (data.PayloadNames ?? []).Zip(data.Payload ?? [], (name, value) => name + "=" + value));
        var text = data.EventName + " thread " + data.OSThreadId + " " + payload;
        lock (events)
        {
            events.Add((data.TimeStamp.ToUniversalTime().Ticks, text.Length > 220 ? text[..220] : text));
        }
    }
}
