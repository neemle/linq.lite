#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 24: terminals after Union and UnionBy. UnionIterator (Union.SpeedOpt.cs) answers Count from a set filled by UnionWith over each operand, First and Any from the first operand that has an element (no set),
// Contains without a comparer from the operands one after the other, and Last and ElementAt by enumerating through MoveNext; UnionBy is a compiler iterator, so every terminal enumerates it. A comparer that logs its calls
// and traced operands show the order. Baseline against Soft is the only claim.
internal sealed class ModComparerA24 : IEqualityComparer<int>
{
    public bool Equals(int x, int y) { FamilyLog.Log.Add("eq" + x + "," + y); return x % 3 == y % 3; }
    public int GetHashCode(int value) { FamilyLog.Log.Add("h" + value); return value % 3; }
}

internal static partial class Program
{
    static string CallsA24(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }
    static int KeyA24(int x) { FamilyLog.Log.Add("k" + x); return x % 3; }

    [CorpusEntry] static void BatchA24()
    {
        int[] a = { 3, 1, 2, 4 };
        int[] b = { 2, 5, 9, 1 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var lb = new List<int>(b);
        var cmp = new ModComparerA24();
        Value("bA24-count", CallsA24(() => a.Union(b).Count()));
        Value("bA24-count-lists", CallsA24(() => la.Union(lb).Count()));
        Value("bA24-count-comparer", CallsA24(() => a.Union(b, cmp).Count()));
        Value("bA24-count-empty-first", CallsA24(() => none.Union(b).Count()));
        Value("bA24-count-empty-second", CallsA24(() => a.Union(none).Count()));
        Value("bA24-any", CallsA24(() => a.Union(b).Any()));
        Value("bA24-any-empty-first", CallsA24(() => none.Union(b).Any()));
        Value("bA24-any-empty", CallsA24(() => none.Union(none).Any()));
        Value("bA24-first", CallsA24(() => a.Union(b).First()));
        Value("bA24-first-empty-first", CallsA24(() => none.Union(lb).First()));
        Value("bA24-first-empty", CallsA24(() => none.Union(none).First()));
        Value("bA24-firstordefault-empty", CallsA24(() => none.Union(none).FirstOrDefault()));
        Value("bA24-first-comparer", CallsA24(() => a.Union(b, cmp).First()));
        Value("bA24-last", CallsA24(() => a.Union(b).Last()));
        Value("bA24-last-comparer", CallsA24(() => a.Union(b, cmp).Last()));
        Value("bA24-last-empty", CallsA24(() => none.Union(none).Last()));
        Value("bA24-lastordefault-lists", CallsA24(() => la.Union(lb).LastOrDefault()));
        Value("bA24-elementat-0", CallsA24(() => a.Union(b, cmp).ElementAt(0)));
        Value("bA24-elementat", CallsA24(() => a.Union(b).ElementAt(5)));
        Value("bA24-elementat-comparer", CallsA24(() => a.Union(b, cmp).ElementAt(2)));
        Value("bA24-elementat-out", CallsA24(() => a.Union(b).ElementAt(50)));
        Value("bA24-elementat-negative", CallsA24(() => a.Union(b).ElementAt(-1)));
        Value("bA24-elementatordefault-out", CallsA24(() => a.Union(b).ElementAtOrDefault(50)));
        Value("bA24-elementatordefault-0-empty", CallsA24(() => none.Union(none).ElementAtOrDefault(0)));
        Value("bA24-contains", CallsA24(() => a.Union(b).Contains(9)));
        Value("bA24-contains-missing", CallsA24(() => la.Union(lb).Contains(77)));
        Value("bA24-contains-comparer", CallsA24(() => a.Union(b, cmp).Contains(7)));
        Value("bA24-contains-comparer-missing", CallsA24(() => a.Union(b, cmp).Contains(6)));
        Value("bA24-null-first", CallsA24(() => ((int[])null!).Union(b).Count()));
        Value("bA24-null-second", CallsA24(() => a.Union((int[])null!).Count()));
        Value("bA24-unionby-count", CallsA24(() => a.UnionBy(b, x => KeyA24(x)).Count()));
        Value("bA24-unionby-first", CallsA24(() => a.UnionBy(b, x => KeyA24(x)).First()));
        Value("bA24-unionby-last", CallsA24(() => a.UnionBy(b, x => KeyA24(x)).Last()));
        Value("bA24-unionby-any", CallsA24(() => none.UnionBy(b, x => KeyA24(x)).Any()));
        Value("bA24-unionby-elementat", CallsA24(() => la.UnionBy(lb, x => KeyA24(x)).ElementAt(1)));
        Value("bA24-unionby-contains", CallsA24(() => a.UnionBy(b, x => KeyA24(x)).Contains(9)));
        Value("bA24-unionby-toarray", CallsA24(() => string.Join(",", a.UnionBy(b, x => KeyA24(x)).ToArray())));
        var t1 = new TracedSource<int>("t", 1, 2, 1);
        var t2 = new TracedSource<int>("u", 2, 3);
        Value("bA24-traced-last", CallsA24(() => t1.Union(t2).Last()));
        Value("bA24-traced-count", CallsA24(() => t1.Union(t2).Count()));
        Value("bA24-traced-unionby-first", CallsA24(() => t1.UnionBy(t2, x => KeyA24(x)).First()));
        Value("bA24-traced-unionby-count", CallsA24(() => t1.UnionBy(t2, x => KeyA24(x)).Count()));
        Value("bA24-where-union-last", CallsA24(() => a.Where(x => x > 1).Union(b).Last()));
    }
}
