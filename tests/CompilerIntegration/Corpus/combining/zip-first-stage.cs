#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 23: Zip as the first stage over any source and any second operand, the tuple overload, the three-sequence overload and the result-selector overload, before every terminal. ZipIterator (Zip.cs) is a
// compiler iterator: no Iterator<T> override answers Count, First, Last, ElementAt or Contains for it, so each enumerates it, taking all enumerators when the first MoveNext runs and advancing them in order. Traced
// sources and logged selectors show the order of the reads and the disposals. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA23(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }
    static int SelA23(int x, string s) { FamilyLog.Log.Add("z" + x + s); return x + s.Length; }
    static string Join23<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));

    [CorpusEntry] static void BatchA23()
    {
        int[] a = { 3, 1, 2, 4 };
        string[] b = { "a", "bb", "c" };
        double[] c = { 1.5, 2.5 };
        var la = new List<int>(a);
        var lb = new List<string>(b);
        IEnumerable<int> ie = a;
        int[] none = Array.Empty<int>();
        Value("bA23-tuple-toarray", CallsA23(() => Join23(a.Zip(b).ToArray())));
        Value("bA23-tuple-tolist", CallsA23(() => Join23(la.Zip(lb).ToList())));
        Value("bA23-tuple-count", CallsA23(() => a.Zip(b).Count()));
        Value("bA23-tuple-longcount", CallsA23(() => a.Zip(b).LongCount()));
        Value("bA23-tuple-any", CallsA23(() => a.Zip(b).Any()));
        Value("bA23-tuple-any-empty", CallsA23(() => none.Zip(b).Any()));
        Value("bA23-tuple-first", CallsA23(() => a.Zip(b).First()));
        Value("bA23-tuple-first-empty", CallsA23(() => none.Zip(b).First()));
        Value("bA23-tuple-firstordefault", CallsA23(() => none.Zip(b).FirstOrDefault()));
        Value("bA23-tuple-last", CallsA23(() => a.Zip(b).Last()));
        Value("bA23-tuple-lastordefault", CallsA23(() => la.Zip(lb).LastOrDefault()));
        Value("bA23-tuple-elementat", CallsA23(() => a.Zip(b).ElementAt(1)));
        Value("bA23-tuple-elementat-out", CallsA23(() => a.Zip(b).ElementAt(7)));
        Value("bA23-tuple-elementatordefault", CallsA23(() => a.Zip(b).ElementAtOrDefault(-1)));
        Value("bA23-selector-toarray", CallsA23(() => Join23(a.Zip(b, (x, s) => SelA23(x, s)).ToArray())));
        Value("bA23-selector-count", CallsA23(() => la.Zip(b, (x, s) => SelA23(x, s)).Count()));
        Value("bA23-selector-first", CallsA23(() => a.Zip(lb, (x, s) => SelA23(x, s)).First()));
        Value("bA23-selector-last", CallsA23(() => a.Zip(b, (x, s) => SelA23(x, s)).Last()));
        Value("bA23-selector-tolist-ienumerable", CallsA23(() => Join23(ie.Zip(b, (x, s) => SelA23(x, s)).ToList())));
        Value("bA23-selector-contains", CallsA23(() => a.Zip(b, (x, s) => SelA23(x, s)).Contains(2)));
        Value("bA23-selector-elementat", CallsA23(() => a.Zip(b, (x, s) => SelA23(x, s)).ElementAt(2)));
        Value("bA23-triple-toarray", CallsA23(() => Join23(a.Zip(b, c).ToArray())));
        Value("bA23-triple-tolist", CallsA23(() => Join23(la.Zip(lb, c).ToList())));
        Value("bA23-triple-count", CallsA23(() => a.Zip(b, c).Count()));
        Value("bA23-triple-first", CallsA23(() => a.Zip(b, c).First()));
        Value("bA23-triple-last", CallsA23(() => a.Zip(b, c).Last()));
        Value("bA23-triple-elementat", CallsA23(() => a.Zip(b, c).ElementAt(1)));
        Value("bA23-triple-any-empty", CallsA23(() => a.Zip(b, none).Any()));
        Value("bA23-triple-select", CallsA23(() => Join23(a.Zip(b, c).Select(t => t.Item1 + t.Item3).ToArray())));
        Value("bA23-triple-where", CallsA23(() => Join23(a.Zip(b, c).Where(t => t.Item1 > 1).ToList())));
        Value("bA23-triple-null-third", CallsA23(() => a.Zip(b, (IEnumerable<double>)null!).Count()));
        Value("bA23-triple-null-second", CallsA23(() => a.Zip((IEnumerable<string>)null!, c).Count()));
        Value("bA23-tuple-null-second", CallsA23(() => a.Zip((IEnumerable<string>)null!).Count()));
        Value("bA23-upstream-where-count", CallsA23(() => a.Where(x => x > 1).Zip(b).Count()));
        Value("bA23-upstream-select-count", CallsA23(() => a.Select(x => SelA23(x, "q")).Zip(b).Count()));
        Value("bA23-upstream-where-triple", CallsA23(() => Join23(a.Where(x => x > 1).Zip(b, c).ToList())));
        Value("bA23-upstream-select-last", CallsA23(() => a.Select(x => SelA23(x, "q")).Zip(b).Last()));
        var t1 = new TracedSource<int>("t", 1, 2, 3);
        var t2 = new TracedSource<string>("u", "x", "y");
        var t3 = new TracedSource<double>("v", 0.5, 1.5, 2.5);
        Value("bA23-traced-tuple-toarray", CallsA23(() => Join23(t1.Zip(t2).ToArray())));
        Value("bA23-traced-tuple-first", CallsA23(() => t1.Zip(t2).First()));
        Value("bA23-traced-tuple-count", CallsA23(() => t1.Zip(t2).Count()));
        Value("bA23-traced-tuple-last", CallsA23(() => t1.Zip(t2).Last()));
        Value("bA23-traced-triple-toarray", CallsA23(() => Join23(t1.Zip(t2, t3).ToArray())));
        Value("bA23-traced-triple-first", CallsA23(() => t1.Zip(t2, t3).First()));
        Value("bA23-traced-triple-any", CallsA23(() => t1.Zip(t2, t3).Any()));
        Value("bA23-traced-triple-where-before", CallsA23(() => Join23(t1.Where(x => x > 1).Zip(t2, t3).ToArray())));
        Value("bA23-traced-selector-elementat", CallsA23(() => t1.Zip(t2, (x, s) => SelA23(x, s)).ElementAt(1)));
        Value("bA23-traced-selector-contains", CallsA23(() => t1.Zip(t2, (x, s) => SelA23(x, s)).Contains(99)));
        Value("bA23-traced-first-shorter", CallsA23(() => Join23(t2.Zip(t1, t3).ToList())));
        Value("bA23-traced-third-shorter", CallsA23(() => Join23(t1.Zip(t3, t2).ToList())));
    }
}
