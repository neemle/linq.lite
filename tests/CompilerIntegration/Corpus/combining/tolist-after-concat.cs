#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 35: ToList directly after a Concat behind Where and Select stages. ConcatIterator.ToList (Concat.SpeedOpt.cs) sizes the list with the cheap count of both operands when both have one (a Select over an array or a List
// counts without running the selector, a Where has none) and with the default capacity otherwise, then adds each operand with AddRange; an empty array in front (what Where and Select return for an empty array) makes Concat answer the
// second operand itself. The capacity of the list and the logged calls are part of the claim. Baseline against Soft is the only claim.
internal sealed class ModComparerA35 : IEqualityComparer<int>
{
    public bool Equals(int x, int y) { FamilyLog.Log.Add("eq" + x + "," + y); return x % 3 == y % 3; }
    public int GetHashCode(int value) { FamilyLog.Log.Add("h" + value); return value % 3; }
}

internal static partial class Program
{
    static string CallsA35(Func<List<int>> action)
    {
        try { var value = action(); return string.Join(",", value) + "#" + value.Capacity + "|" + TakeLog(); }
        catch (Exception e) { return (e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }
    static bool WA35(int x) { FamilyLog.Log.Add("w" + x); return x > 1; }
    static int SA35(int x) { FamilyLog.Log.Add("s" + x); return x * 2; }

    [CorpusEntry] static void BatchA35()
    {
        int[] a = { 3, 1, 2, 4, 5 };
        int[] b = { 2, 4, 9 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var lb = new List<int>(b);
        Value("bA35-select-concat", CallsA35(() => a.Select(x => SA35(x)).Concat(b).ToList()));
        Value("bA35-select-concat-list", CallsA35(() => la.Select(x => SA35(x)).Concat(lb).ToList()));
        Value("bA35-where-concat", CallsA35(() => a.Where(x => WA35(x)).Concat(b).ToList()));
        Value("bA35-where-concat-list", CallsA35(() => la.Where(x => WA35(x)).Concat(lb).ToList()));
        Value("bA35-where-select-concat", CallsA35(() => a.Where(x => WA35(x)).Select(x => SA35(x)).Concat(b).ToList()));
        Value("bA35-select-where-concat", CallsA35(() => a.Select(x => SA35(x)).Where(x => WA35(x)).Concat(b).ToList()));
        Value("bA35-select-select-concat", CallsA35(() => a.Select(x => SA35(x)).Select(x => x + 1).Concat(b).ToList()));
        Value("bA35-where-concat-empty-second", CallsA35(() => a.Where(x => WA35(x)).Concat(none).ToList()));
        Value("bA35-select-concat-empty-second", CallsA35(() => a.Select(x => SA35(x)).Concat(none).ToList()));
        Value("bA35-select-concat-empty-source", CallsA35(() => none.Select(x => SA35(x)).Concat(b).ToList()));
        Value("bA35-where-concat-empty-source", CallsA35(() => none.Where(x => WA35(x)).Concat(b).ToList()));
        Value("bA35-where-concat-empty-both", CallsA35(() => none.Where(x => WA35(x)).Concat(none).ToList()));
        Value("bA35-where-concat-nothing-passes", CallsA35(() => a.Where(x => x > 99).Concat(b).ToList()));
        Value("bA35-where-concat-many", CallsA35(() => a.Where(x => x > 0).Concat(Enumerable.Range(0, 20).ToArray()).ToList()));
        Value("bA35-select-concat-many", CallsA35(() => a.Select(x => x).Concat(Enumerable.Range(0, 20).ToList()).ToList()));
        Value("bA35-where-concat-null-second", CallsA35(() => a.Where(x => x > 0).Concat((int[])null!).ToList()));
        Value("bA35-select-concat-list-empty-list", CallsA35(() => la.Select(x => SA35(x)).Concat(new List<int>()).ToList()));
        Value("bA35-where-union", CallsA35(() => a.Where(x => WA35(x)).Union(b).ToList()));
        Value("bA35-select-union", CallsA35(() => a.Select(x => SA35(x)).Union(b).ToList()));
        Value("bA35-select-union-list", CallsA35(() => la.Select(x => x + 1).Union(lb).ToList()));
        Value("bA35-where-union-comparer", CallsA35(() => a.Where(x => WA35(x)).Union(b, new ModComparerA35()).ToList()));
        Value("bA35-where-union-empty-source", CallsA35(() => none.Where(x => WA35(x)).Union(b).ToList()));
        Value("bA35-where-union-empty-second", CallsA35(() => a.Where(x => WA35(x)).Union(none).ToList()));
        Value("bA35-where-union-many", CallsA35(() => a.Where(x => x > 0).Union(Enumerable.Range(0, 20).ToArray()).ToList()));
        Value("bA35-where-union-null-second", CallsA35(() => a.Where(x => x > 0).Union((int[])null!).ToList()));
        Value("bA35-select-empty-list-concat", CallsA35(() => new List<int>().Select(x => SA35(x)).Concat(lb).ToList()));
    }
}
