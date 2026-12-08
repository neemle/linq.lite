#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 27: First, FirstOrDefault, Last, LastOrDefault, Count and Contains after Reverse. ReverseIterator (Reverse.SpeedOpt.cs) answers each from its source: its first is the source's last (the source's
// TryGetLast, the last item of an IList, the end of an enumeration), its last is the source's first, its count is the count of the source and Contains asks the source. The logged calls of the lambdas and the
// traced sources are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA27(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }
    static bool WA27(int x) { FamilyLog.Log.Add("w" + x); return x > 1; }
    static int SA27(int x) { FamilyLog.Log.Add("s" + x); return x * 2; }

    [CorpusEntry] static void BatchA27()
    {
        int[] a = { 3, 1, 2, 4 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        IEnumerable<int> ie = a;
        Value("bA27-array-first", CallsA27(() => Enumerable.Reverse(a).First()));
        Value("bA27-array-last", CallsA27(() => Enumerable.Reverse(a).Last()));
        Value("bA27-array-first-empty", CallsA27(() => Enumerable.Reverse(none).First()));
        Value("bA27-array-firstordefault-empty", CallsA27(() => Enumerable.Reverse(none).FirstOrDefault()));
        Value("bA27-array-lastordefault", CallsA27(() => Enumerable.Reverse(a).LastOrDefault()));
        Value("bA27-array-count", CallsA27(() => Enumerable.Reverse(a).Count()));
        Value("bA27-array-contains", CallsA27(() => Enumerable.Reverse(a).Contains(2)));
        Value("bA27-array-contains-missing", CallsA27(() => Enumerable.Reverse(a).Contains(20)));
        Value("bA27-list-first", CallsA27(() => Enumerable.Reverse(la).First()));
        Value("bA27-list-last", CallsA27(() => Enumerable.Reverse(la).Last()));
        Value("bA27-list-count", CallsA27(() => Enumerable.Reverse(la).Count()));
        Value("bA27-enumerable-first", CallsA27(() => Enumerable.Reverse(ie).First()));
        Value("bA27-enumerable-last", CallsA27(() => Enumerable.Reverse(ie).Last()));
        Value("bA27-where-first", CallsA27(() => Enumerable.Reverse(a.Where(x => WA27(x))).First()));
        Value("bA27-where-last", CallsA27(() => Enumerable.Reverse(a.Where(x => WA27(x))).Last()));
        Value("bA27-where-lastordefault-none", CallsA27(() => Enumerable.Reverse(a.Where(x => x > 99)).LastOrDefault()));
        Value("bA27-where-count", CallsA27(() => Enumerable.Reverse(a.Where(x => WA27(x))).Count()));
        Value("bA27-where-contains", CallsA27(() => Enumerable.Reverse(la.Where(x => WA27(x))).Contains(4)));
        Value("bA27-select-first", CallsA27(() => Enumerable.Reverse(a.Select(x => SA27(x))).First()));
        Value("bA27-select-last", CallsA27(() => Enumerable.Reverse(a.Select(x => SA27(x))).Last()));
        Value("bA27-select-count", CallsA27(() => Enumerable.Reverse(a.Select(x => SA27(x))).Count()));
        Value("bA27-select-contains", CallsA27(() => Enumerable.Reverse(la.Select(x => SA27(x))).Contains(4)));
        Value("bA27-select-where-first", CallsA27(() => Enumerable.Reverse(a.Select(x => SA27(x)).Where(x => WA27(x))).First()));
        Value("bA27-skip-first", CallsA27(() => Enumerable.Reverse(a.Skip(1)).First()));
        Value("bA27-null", CallsA27(() => Enumerable.Reverse((int[])null!).First()));
        var traced = new TracedSource<int>("t", 1, 2, 3);
        Value("bA27-traced-first", CallsA27(() => Enumerable.Reverse(traced).First()));
        Value("bA27-traced-last", CallsA27(() => Enumerable.Reverse(traced).Last()));
        Value("bA27-traced-count", CallsA27(() => Enumerable.Reverse(traced).Count()));
        Value("bA27-traced-contains", CallsA27(() => Enumerable.Reverse(traced).Contains(2)));
        Value("bA27-traced-where-last", CallsA27(() => Enumerable.Reverse(traced.Where(x => WA27(x))).Last()));
    }
}
