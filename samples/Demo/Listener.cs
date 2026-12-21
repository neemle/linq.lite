// Investigation only (LINQ-303): the in-process runtime event window, compiled in with -p:DiagListener=true.
#if DIAG_LISTENER
using System.Diagnostics.Tracing;

sealed class Listener : EventListener
{
    const long Gc = 0x1, Loader = 0x8, Jit = 0x10, Contention = 0x4000, Exceptions = 0x8000, Threading = 0x10000, Type = 0x80000;
    static readonly Listener Instance = new();
    readonly List<(long Ticks, string Text)> seen = [];

    public static bool Active => Instance is not null;

    public static List<string> Around(long ticks)
    {
        Thread.Sleep(600);
        var found = new List<string>();
        lock (Instance.seen)
        {
            foreach (var (when, text) in Instance.seen)
                if (Math.Abs(when - ticks) < TimeSpan.TicksPerMillisecond * 60) found.Add($"ev {(when - ticks) / 10} us {text}");
        }
        return found;
    }

    protected override void OnEventSourceCreated(EventSource source)
    {
        if (source.Name == "Microsoft-Windows-DotNETRuntime")
            EnableEvents(source, EventLevel.Informational, (EventKeywords)(Gc | Loader | Jit | Contention | Exceptions | Threading | Type));
    }

    protected override void OnEventWritten(EventWrittenEventArgs data)
    {
        var payload = data.Payload is null ? "" : string.Join(',', data.Payload);
        lock (seen) seen.Add((data.TimeStamp.ToUniversalTime().Ticks, $"{data.EventName} {payload}"));
    }
}
#else
static class Listener
{
    public static bool Active => false;

    public static List<string> Around(long ticks) => [];
}
#endif
