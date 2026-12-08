#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 31: Reverse, then one or more Select calls, then First, FirstOrDefault, Last or LastOrDefault. The Select iterator over ReverseIterator asks its source for the first or last element and runs the combined selectors on that
// element only (IteratorSelectIterator.TryGetFirst, TryGetLast), and the ReverseIterator answers from the other end of its source: the logged selector calls and the traced sources are part of the claim. Baseline against Soft is the
// only claim.
internal static partial class Program
{
    static string CallsA31(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }
    static bool WA31(int x) { FamilyLog.Log.Add("w" + x); return x > 1; }
    static int SA31(int x) { FamilyLog.Log.Add("s" + x); return x * 2; }
    static string TA31(int x) { FamilyLog.Log.Add("t" + x); return "<" + x + ">"; }

    [CorpusEntry] static void BatchA31()
    {
        int[] a = { 3, 1, 2, 4 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        IEnumerable<int> ie = a;
        Value("bA31-array-first", CallsA31(() => Enumerable.Reverse(a).Select(x => SA31(x)).First()));
        Value("bA31-array-last", CallsA31(() => Enumerable.Reverse(a).Select(x => SA31(x)).Last()));
        Value("bA31-array-firstordefault-empty", CallsA31(() => Enumerable.Reverse(none).Select(x => SA31(x)).FirstOrDefault()));
        Value("bA31-array-lastordefault", CallsA31(() => Enumerable.Reverse(a).Select(x => SA31(x)).LastOrDefault()));
        Value("bA31-array-first-empty", CallsA31(() => Enumerable.Reverse(none).Select(x => SA31(x)).First()));
        Value("bA31-list-first", CallsA31(() => Enumerable.Reverse(la).Select(x => SA31(x)).First()));
        Value("bA31-list-last", CallsA31(() => Enumerable.Reverse(la).Select(x => SA31(x)).Last()));
        Value("bA31-two-selects-first", CallsA31(() => Enumerable.Reverse(a).Select(x => SA31(x)).Select(x => TA31(x)).First()));
        Value("bA31-two-selects-last", CallsA31(() => Enumerable.Reverse(la).Select(x => SA31(x)).Select(x => TA31(x)).Last()));
        Value("bA31-enumerable-first", CallsA31(() => Enumerable.Reverse(ie).Select(x => SA31(x)).First()));
        Value("bA31-enumerable-last", CallsA31(() => Enumerable.Reverse(ie).Select(x => SA31(x)).Last()));
        Value("bA31-where-first", CallsA31(() => Enumerable.Reverse(a.Where(x => WA31(x))).Select(x => SA31(x)).First()));
        Value("bA31-where-last", CallsA31(() => Enumerable.Reverse(la.Where(x => WA31(x))).Select(x => SA31(x)).Last()));
        Value("bA31-where-none-firstordefault", CallsA31(() => Enumerable.Reverse(a.Where(x => x > 99)).Select(x => SA31(x)).FirstOrDefault()));
        Value("bA31-select-before-first", CallsA31(() => Enumerable.Reverse(a.Select(x => TA31(x))).Select(x => x.Length).First()));
        Value("bA31-null-source", CallsA31(() => Enumerable.Reverse((int[])null!).Select(x => SA31(x)).First()));
        Value("bA31-null-selector", CallsA31(() => Enumerable.Reverse(a).Select((Func<int, int>)null!).First()));
        var traced = new TracedSource<int>("t", 1, 2, 3);
        Value("bA31-traced-first", CallsA31(() => Enumerable.Reverse(traced).Select(x => SA31(x)).First()));
        Value("bA31-traced-last", CallsA31(() => Enumerable.Reverse(traced).Select(x => SA31(x)).Last()));
        Value("bA31-traced-where-first", CallsA31(() => Enumerable.Reverse(traced.Where(x => WA31(x))).Select(x => SA31(x)).First()));
    }
}
