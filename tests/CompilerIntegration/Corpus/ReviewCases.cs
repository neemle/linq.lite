using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Linq;

// Proof cases for the section 803 full-review findings L-F1, L-F2 and L-F3. Each prints a line that must be identical for the plain BCL build (Baseline)
// and the rewritten build (Soft); a rewrite that changes which enumerator is read, which selector calls happen, or leaks a pooled buffer prints a different line.
internal sealed class ReviewProbe : Exception { }
internal sealed class ReviewRow { public int Value; }

// Public pattern GetEnumerator and a different explicit IEnumerable<int> implementation (L-F1).
internal sealed class SplitSequence : IEnumerable<int>
{
    private readonly List<string> trace = new();
    internal string Trace => string.Join(",", trace);
    internal bool Matches(int value) { trace.Add("predicate:" + value); return value == 7; }
    public IEnumerator<int> GetEnumerator() => Enumerate("pattern", 0);
    IEnumerator<int> IEnumerable<int>.GetEnumerator() => Enumerate("interface", 7);
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<int>)this).GetEnumerator();
    private IEnumerator<int> Enumerate(string entry, int value)
    {
        trace.Add(entry);
        try { yield return value; }
        finally { trace.Add("dispose"); }
    }
}

// An interface that redeclares GetEnumerator: a foreach over this static type binds the redeclared method, BCL LINQ enumerates IEnumerable<int> (A-F1).
internal interface IAlternateSequence : IEnumerable<int> { new IEnumerator<int> GetEnumerator(); }

internal sealed class AlternateSequence : IAlternateSequence
{
    private readonly List<string> trace = new();
    internal string Trace => string.Join(",", trace);
    internal bool Matches(int value) { trace.Add("predicate:" + value); return value == 7; }
    public IEnumerator<int> GetEnumerator() => Enumerate("pattern", 0);
    IEnumerator<int> IEnumerable<int>.GetEnumerator() => Enumerate("interface", 7);
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<int>)this).GetEnumerator();
    private IEnumerator<int> Enumerate(string entry, int value)
    {
        trace.Add(entry);
        try { yield return value; }
        finally { trace.Add("dispose"); }
    }
}

// Counts ArrayPool rent/return events written by the calling thread inside a Begin/End window (L-F2).
internal sealed class PoolWatch : EventListener
{
    private int thread;
    internal int Rents;
    internal int Returns;
    internal void Begin() { Rents = 0; Returns = 0; thread = Environment.CurrentManagedThreadId; }
    internal void End() => thread = 0;
    protected override void OnEventSourceCreated(EventSource source)
    {
        if (source.Name == "System.Buffers.ArrayPoolEventSource") EnableEvents(source, EventLevel.Verbose);
    }
    protected override void OnEventWritten(EventWrittenEventArgs args)
    {
        if (thread == 0 || thread != Environment.CurrentManagedThreadId) return;
        if (args.EventName == "BufferRented") Rents++;
        if (args.EventName == "BufferReturned") Returns++;
    }
}

internal static partial class Program
{
    static void Review()
    {
        var split = new SplitSequence();
        var splitAny = split.Any(value => split.Matches(value)); // fallback
        Value("split-any", splitAny + "|" + split.Trace);

        var alternate = new AlternateSequence();
        IAlternateSequence alternateSource = alternate;
        var alternateAny = alternateSource.Any(value => alternate.Matches(value)); // fallback
        Value("split-interface-any", alternateAny + "|" + alternate.Trace);

        var seen = new List<int>();
        string skipped;
        try { skipped = string.Join(",", new[] { 1, 2 }.Select(value => { seen.Add(value); if (value == 1) throw new ReviewProbe(); return value * 10; }).Skip(1).ToArray()); } // fallback
        catch (ReviewProbe) { skipped = "ReviewProbe"; }
        Value("select-skip", skipped + "|" + string.Join(",", seen));

        seen.Clear();
        try { skipped = string.Join(",", new[] { 1, 2, 3 }.Select(value => { seen.Add(value); if (value == 1) throw new ReviewProbe(); return value * 10; }).Skip(1).Take(1).ToArray()); } // fallback
        catch (ReviewProbe) { skipped = "ReviewProbe"; }
        Value("select-skip-take", skipped + "|" + string.Join(",", seen));

        ReviewRow[] rows = { new ReviewRow { Value = 1 }, new ReviewRow { Value = 2 } };
        using var watch = new PoolWatch();
        bool threw = false;
        watch.Begin();
        try { rows.Where(row => row.Value == 2 ? throw new ReviewProbe() : true).ToArray(); }
        catch (ReviewProbe) { threw = true; }
        finally { watch.End(); }
        Value("pool-throw", threw + "|balanced=" + (watch.Rents == watch.Returns));

        watch.Begin();
        var kept = rows.Where(row => row.Value > 0).ToArray();
        watch.End();
        Value("pool-success", kept.Length + "|balanced=" + (watch.Rents == watch.Returns));
    }
}
