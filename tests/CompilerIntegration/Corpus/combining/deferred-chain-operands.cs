#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 29: Concat, Intersect, Except, Union and Zip whose second operand is a deferred LINQ chain over a local (b.Where(...), b.Select(...).Skip(1)). Building the operand has no effect, so the helper builds it where the call
// does; its lambdas run when the sequence is enumerated, in the order the BCL enumerates it (Concat after the first sequence is done, the set operators and Zip on the first MoveNext). A null root fails the same way in both.
// Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA29(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : "Exception") + "|" + TakeLog(); }
    }
    static string Join29<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));
    static bool WA29(int x) { FamilyLog.Log.Add("w" + x); return x > 1; }
    static int SA29(int x) { FamilyLog.Log.Add("s" + x); return x * 2; }

    [CorpusEntry] static void BatchA29()
    {
        int[] a = { 3, 1, 2, 4 };
        int[] b = { 2, 4, 9, 1 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        int[]? nullB = null;
        Value("bA29-concat-where-count", CallsA29(() => a.Where(x => WA29(x)).Concat(b.Select(y => SA29(y))).Count()));
        Value("bA29-concat-where-toarray", CallsA29(() => Join29(a.Where(x => WA29(x)).Concat(lb.Where(y => WA29(y))).ToArray())));
        Value("bA29-concat-select-then-where", CallsA29(() => Join29(a.Select(x => SA29(x)).Concat(b.Select(y => SA29(y))).Where(z => z > 2).ToArray())));
        Value("bA29-concat-skip-take", CallsA29(() => Join29(la.Where(x => x > 0).Concat(b.Skip(1).Take(2)).ToList())));
        Value("bA29-concat-last", CallsA29(() => la.Where(x => x > 0).Concat(b.Where(y => WA29(y))).Last()));
        Value("bA29-concat-first", CallsA29(() => la.Where(x => WA29(x)).Concat(b.Where(y => WA29(y))).First()));
        Value("bA29-concat-chain-operand", CallsA29(() => Join29(a.Where(x => x > 1).Concat(b.Where(y => y > 1).Select(y => SA29(y)).Skip(1)).ToArray())));
        Value("bA29-concat-null-root", CallsA29(() => Join29(a.Where(x => x > 1).Concat(nullB!.Where(y => y > 1)).ToArray())));
        Value("bA29-intersect-where", CallsA29(() => Join29(a.Intersect(b.Where(y => WA29(y))).ToArray())));
        Value("bA29-intersect-take0", CallsA29(() => Join29(a.Intersect(b.Where(y => WA29(y))).Take(0).ToArray())));
        Value("bA29-intersect-first", CallsA29(() => a.Intersect(b.Select(y => SA29(y))).First()));
        Value("bA29-except-skip", CallsA29(() => Join29(a.Except(b.Skip(1)).ToList())));
        Value("bA29-except-select-count", CallsA29(() => la.Except(b.Select(y => SA29(y))).Count()));
        Value("bA29-except-null-root", CallsA29(() => Join29(a.Except(nullB!.Skip(1)).ToList())));
        Value("bA29-union-select-where", CallsA29(() => Join29(la.Where(x => x > 0).Union(b.Select(y => y + 1)).ToArray())));
        Value("bA29-zip-where-selector", CallsA29(() => Join29(a.Zip(b.Where(y => WA29(y)), (x, y) => x + y).ToArray())));
        Value("bA29-zip-where-tuple-count", CallsA29(() => a.Zip(lb.Select(y => SA29(y))).Count()));
        Value("bA29-zip-null-root", CallsA29(() => a.Zip(nullB!.Where(y => y > 0)).Count()));
    }
}
