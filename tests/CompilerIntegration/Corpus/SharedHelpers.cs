using System.Collections.Generic;
using System.Collections;
using System.Diagnostics.Tracing;
using System.Linq;
using System;

// Types and helpers that several case files use; moved out of the case files (their lines left blank there, so no site moved) so each case file can be compiled in a shard of its own.

// from FamilyCases.cs
internal static class FamilyLog
{
    internal static readonly List<string> Log = new();
    internal static string Take() { var text = string.Join(",", Log); Log.Clear(); return text; }
}

// from FamilyCases.cs
internal sealed class TracedSource<T> : IEnumerable<T>
{
    private readonly string name;
    private readonly T[] items;
    internal TracedSource(string name, params T[] items) { this.name = name; this.items = items; }
    public IEnumerator<T> GetEnumerator() { FamilyLog.Log.Add(name + ":get"); return Walk(); }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    private IEnumerator<T> Walk()
    {
        try { foreach (var item in items) { FamilyLog.Log.Add(name + ":next"); yield return item; } }
        finally { FamilyLog.Log.Add(name + ":dispose"); }
    }
}

// from FamilyCases.cs
internal sealed class TraceComparer : IEqualityComparer<int>
{
    public bool Equals(int x, int y) { FamilyLog.Log.Add("eq" + x + "," + y); return x % 10 == y % 10; }
    public int GetHashCode(int value) { FamilyLog.Log.Add("hash" + value); return value % 10; }
}

// from NumericCases.cs
internal sealed record Num(int I, long L, float F, double D, decimal M, int? NI, long? NL, float? NF, double? ND, decimal? NM);

// from ReviewCases.cs
internal sealed class ReviewProbe : Exception { }

// from ReviewCases.cs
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
    // from FamilyCases.cs
    static void ErrorP(string name, Action action) { try { action(); Console.WriteLine(name + ":none"); } catch (ArgumentException e) { Console.WriteLine(name + ":" + (e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : "ArgumentException") + "(" + e.ParamName + ")"); } }
    // from FamilyCases.cs
    static string Pooled(PoolWatch watch, Func<object> query)
    {
        string text;
        watch.Begin();
        try { text = Convert.ToString(query(), System.Globalization.CultureInfo.InvariantCulture); }
        catch (ReviewProbe) { text = "ReviewProbe"; }
        finally { watch.End(); }
        return text + "|balanced=" + (watch.Rents == watch.Returns);
    }
    // from DictionaryCases.cs
    static string Pairs(IEnumerable entries)
    {
        var text = new System.Text.StringBuilder();
        foreach (var entry in entries) text.Append(entry).Append(';');
        return text.ToString();
    }
    // from NumericCases.cs
    static void Outcome(string name, Func<object> action)
    {
        try { Console.WriteLine(name + ":" + Convert.ToString(action(), System.Globalization.CultureInfo.InvariantCulture)); }
        catch (Exception e)
        {
            var kind = e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentException ? "ArgumentException" : e is OverflowException ? "OverflowException" : e is InvalidOperationException ? "InvalidOperationException" : "Exception";
            Console.WriteLine(name + ":" + kind + (e is ArgumentException argument ? "(" + argument.ParamName + ")" : ""));
        }
    }
    // from Batch18Cases.cs
    static string TakeLog() => FamilyLog.Take();
}
