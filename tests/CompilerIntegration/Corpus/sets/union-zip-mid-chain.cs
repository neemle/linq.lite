#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 5: Union, UnionBy and Zip in the middle of a chain or over non-array operands. Union: one set over the first sequence and the operand, the operand's enumerator created when the first one is done; UnionBy: the same
// keyed; Zip: both enumerators taken when the first MoveNext runs, the second advanced only when the first has an item. A traced source and a counting comparer show the order of the calls. Baseline against Soft is the only claim.
internal sealed class CountingComparerA5 : IEqualityComparer<int>
{
    internal static readonly List<string> Log = new();
    public bool Equals(int x, int y) { Log.Add("eq" + x + "," + y); return x == y; }
    public int GetHashCode(int x) { Log.Add("h" + x); return x; }
}

internal static partial class Program
{
    static string TakeComparerLogA5() { var text = string.Join(",", CountingComparerA5.Log); CountingComparerA5.Log.Clear(); return text; }

    [CorpusEntry] static void BatchA5()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        Outcome("bA5-union-list", () => Show(a.Union(lb).Where(x => x > 1).ToArray()));
        Outcome("bA5-union-list-first", () => Show(la.Union(b).Where(x => x != 4).ToList()));
        Outcome("bA5-union-comparer", () => { CountingComparerA5.Log.Clear(); var r = Show(la.Union(lb, new CountingComparerA5()).Where(x => true).ToArray()); return r + "|" + TakeComparerLogA5(); });
        Outcome("bA5-union-upstream", () => Show(a.Where(x => x > 1).Union(lb).Where(x => x != 7).ToArray()));
        Outcome("bA5-union-sum", () => Show(la.Union(lb).Where(x => true).Select(x => x * 2).Sum()));
        Outcome("bA5-union-direct-max", () => Show(la.Union(lb).Max()));
        Outcome("bA5-union-direct-count-pred", () => Show(la.Union(lb).Count(x => x > 1)));
        Outcome("bA5-union-null-second", () => Show(la.Union((IEnumerable<int>)null!).Where(x => true).ToArray()));
        Outcome("bA5-union-traced", () => { var t = new TracedSource<int>("t", 1, 2, 2); var u = new TracedSource<int>("u", 2, 3); var r = Show(t.Union(u).Where(x => true).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA5-union-traced-first", () => { var t = new TracedSource<int>("t", 1, 2, 2); var u = new TracedSource<int>("u", 2, 3); var r = Show(t.Union(u).Where(x => true).First()); return r + "|" + TakeLog(); });
        Outcome("bA5-unionby-list", () => Show(a.UnionBy(lb, x => x % 3).Where(x => true).ToArray()));
        Outcome("bA5-unionby-comparer", () => Show(la.UnionBy(lb, x => x % 4, EqualityComparer<int>.Default).Where(x => x > 0).ToList()));
        Outcome("bA5-unionby-selector-calls", () => { var calls = new List<int>(); var r = Show(la.UnionBy(lb, x => { calls.Add(x); return x % 3; }).Where(x => true).ToArray()); return r + "|" + string.Join(",", calls); });
        Outcome("bA5-unionby-null-selector", () => Show(la.UnionBy(lb, (Func<int, int>)null!).Where(x => true).ToArray()));
        Outcome("bA5-zip-list-pair", () => Show(la.Zip(lb).Where(p => true).Select(p => p.First * p.Second).ToArray()));
        Outcome("bA5-zip-selector", () => Show(la.Zip(lb, (x, y) => x - y).Where(x => true).ToArray()));
        Outcome("bA5-zip-array-list", () => Show(a.Zip(lb, (x, y) => x + y).Where(x => x > 3).ToList()));
        Outcome("bA5-zip-upstream", () => Show(a.Where(x => x > 1).Zip(lb, (x, y) => x * y).Where(x => true).ToArray()));
        Outcome("bA5-zip-sum", () => Show(la.Zip(lb, (x, y) => x * y).Where(x => true).Sum()));
        Outcome("bA5-zip-take", () => Show(la.Zip(lb, (x, y) => x * y).Take(2).ToArray()));
        Outcome("bA5-zip-skip", () => Show(la.Zip(lb, (x, y) => x * y).Skip(2).Where(x => true).ToArray()));
        Outcome("bA5-zip-direct-sum", () => Show(la.Zip(lb, (x, y) => x * y).Sum()));
        Outcome("bA5-zip-direct-all", () => Show(la.Zip(lb).All(p => p.First >= 0)));
        Outcome("bA5-zip-null-second", () => Show(la.Zip((IEnumerable<int>)null!, (x, y) => x).Where(x => true).ToArray()));
        Outcome("bA5-zip-null-selector", () => Show(la.Zip(lb, (Func<int, int, int>)null!).Where(x => true).ToArray()));
        Outcome("bA5-zip-traced", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Zip(u, (x, y) => x + y).Where(x => true).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA5-zip-traced-first-ends", () => { var t = new TracedSource<int>("t", 1); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Zip(u, (x, y) => x + y).Where(x => true).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA5-zip-traced-upstream", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Where(x => x > 1).Zip(u, (x, y) => x + y).Where(x => true).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA5-zip-different-types", () => Show(la.Zip(new[] { "a", "b", "c" }, (x, s) => s + x).Where(s => true).ToArray()));
    }
}
