#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 22: SelectMany (the plain selector, the indexed selector, the result selector and both together) with Last, ElementAt, Take, and Count and Any after a Select. SelectMany has no TryGetLast and no
// TryGetElementAt, so those enumerate it forward (and so does a Where after it); a Take after it is the IEnumerableSkipTakeIterator, which asks for nothing past the last taken element; a Select over it counts by enumerating
// and runs the selector on every item (Count) or on the first (Any). The logged calls of the lambdas are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA22(Func<object> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentException ? "ArgumentException" : "Exception") + "|" + TakeLog(); }
    }
    static int[] InnerA22(int x) { FamilyLog.Log.Add("m" + x); return new[] { x, x * 10 }; }
    static int[] InnerIndexedA22(int x, int i) { FamilyLog.Log.Add("i" + x + "." + i); return new[] { x, i }; }
    static bool WA22(int x) { FamilyLog.Log.Add("w" + x); return x > 1; }
    static int SA22(int x) { FamilyLog.Log.Add("s" + x); return x + 1; }

    [CorpusEntry] static void BatchA22()
    {
        int[] a = { 1, 2, 3 };
        var la = new List<int>(a);
        int[] none = Array.Empty<int>();
        Value("bA22-last", CallsA22(() => a.SelectMany(x => InnerA22(x)).Last()));
        Value("bA22-last-list", CallsA22(() => la.SelectMany(x => InnerA22(x)).Last()));
        Value("bA22-last-empty", CallsA22(() => none.SelectMany(x => InnerA22(x)).Last()));
        Value("bA22-lastordefault-empty", CallsA22(() => none.SelectMany(x => InnerA22(x)).LastOrDefault()));
        Value("bA22-last-indexed", CallsA22(() => a.SelectMany((x, i) => InnerIndexedA22(x, i)).Last()));
        Value("bA22-last-result-selector", CallsA22(() => a.SelectMany(x => InnerA22(x), (x, y) => x + y).Last()));
        Value("bA22-last-indexed-result-selector", CallsA22(() => a.SelectMany((x, i) => InnerIndexedA22(x, i), (x, y) => x * 100 + y).Last()));
        Value("bA22-last-where-before", CallsA22(() => a.Where(x => WA22(x)).SelectMany(x => InnerA22(x)).Last()));
        Value("bA22-last-where-after", CallsA22(() => a.SelectMany(x => InnerA22(x)).Where(x => WA22(x)).Last()));
        Value("bA22-last-select-before", CallsA22(() => a.Select(x => SA22(x)).SelectMany(x => InnerA22(x)).Last()));
        Value("bA22-last-two-many", CallsA22(() => a.SelectMany(x => InnerA22(x)).SelectMany(x => InnerA22(x)).Last()));
        Value("bA22-elementat", CallsA22(() => a.SelectMany(x => InnerA22(x)).ElementAt(3)));
        Value("bA22-elementat-out", CallsA22(() => a.SelectMany(x => InnerA22(x)).ElementAt(9)));
        Value("bA22-elementat-negative", CallsA22(() => a.SelectMany(x => InnerA22(x)).ElementAtOrDefault(-1)));
        Value("bA22-elementat-indexed", CallsA22(() => a.SelectMany((x, i) => InnerIndexedA22(x, i)).ElementAt(2)));
        Value("bA22-elementat-result-selector", CallsA22(() => la.SelectMany(x => InnerA22(x), (x, y) => x - y).ElementAt(1)));
        Value("bA22-elementat-where-after", CallsA22(() => a.SelectMany(x => InnerA22(x)).Where(x => WA22(x)).ElementAt(2)));
        Value("bA22-elementat-where-before", CallsA22(() => a.Where(x => WA22(x)).SelectMany(x => InnerA22(x)).ElementAt(1)));
        Value("bA22-take-toarray", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(3).ToArray()));
        Value("bA22-take-tolist", CallsA22(() => la.SelectMany(x => InnerA22(x)).Take(4).ToList()));
        Value("bA22-take-boundary", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(2).ToArray()));
        Value("bA22-take-more", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(20).ToArray()));
        Value("bA22-take-zero", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(0).ToArray()));
        Value("bA22-take-negative", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(-2).Count()));
        Value("bA22-take-count", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(3).Count()));
        Value("bA22-take-first", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(3).First()));
        Value("bA22-take-sum", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(3).Sum()));
        Value("bA22-take-any", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(3).Any()));
        Value("bA22-take-last", CallsA22(() => a.SelectMany(x => InnerA22(x)).Take(3).Count()));
        Value("bA22-take-where-after", CallsA22(() => a.SelectMany(x => InnerA22(x)).Where(x => WA22(x)).Take(2).ToArray()));
        Value("bA22-take-select-after", CallsA22(() => a.SelectMany(x => InnerA22(x)).Select(x => SA22(x)).Take(2).ToArray()));
        Value("bA22-take-indexed", CallsA22(() => a.SelectMany((x, i) => InnerIndexedA22(x, i)).Take(3).ToArray()));
        Value("bA22-take-result-selector", CallsA22(() => a.SelectMany(x => InnerA22(x), (x, y) => x + y).Take(3).ToList()));
        Value("bA22-take-where-before", CallsA22(() => a.Where(x => WA22(x)).SelectMany(x => InnerA22(x)).Take(2).ToArray()));
        Value("bA22-take-null-selector", CallsA22(() => a.SelectMany((Func<int, IEnumerable<int>>)null!).Take(2).ToArray()));
        Value("bA22-select-count", CallsA22(() => a.SelectMany(x => InnerA22(x)).Select(x => SA22(x)).Count()));
        Value("bA22-select-any", CallsA22(() => a.SelectMany(x => InnerA22(x)).Select(x => SA22(x)).Any()));
        Value("bA22-select-any-empty", CallsA22(() => none.SelectMany(x => InnerA22(x)).Select(x => SA22(x)).Any()));
        Value("bA22-select-count-indexed", CallsA22(() => a.SelectMany((x, i) => InnerIndexedA22(x, i)).Select(x => SA22(x)).Count()));
        Value("bA22-select-count-result-selector", CallsA22(() => a.SelectMany(x => InnerA22(x), (x, y) => x + y).Select(x => SA22(x)).Count()));
        Value("bA22-where-select-count", CallsA22(() => a.SelectMany(x => InnerA22(x)).Where(x => WA22(x)).Select(x => SA22(x)).Count()));
        Value("bA22-where-select-any", CallsA22(() => a.SelectMany(x => InnerA22(x)).Where(x => WA22(x)).Select(x => SA22(x)).Any()));
    }
}
