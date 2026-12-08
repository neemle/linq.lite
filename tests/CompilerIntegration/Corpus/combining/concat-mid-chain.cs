#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 4: Concat (a run of them) in the middle of a chain over arrays, lists and traced sequences (Concat2Iterator and ConcatNIterator: the enumerator of each operand is created when the one before it is done and
// the one before it is disposed first). A traced source logs the life of its enumerator. Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA4()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> eb = b;
        Outcome("bA4-array-list-where", () => Show(a.Concat(lb).Where(x => x > 1).ToArray()));
        Outcome("bA4-list-array-where", () => Show(la.Concat(b).Where(x => x > 1).ToList()));
        Outcome("bA4-list-list-sum", () => Show(la.Concat(lb).Where(x => x > 1).Select(x => x * 2).Sum()));
        Outcome("bA4-enumerable", () => Show(a.Concat(eb).Where(x => true).ToArray()));
        Outcome("bA4-three", () => Show(a.Concat(lb).Concat(b).Where(x => x != 4).ToArray()));
        Outcome("bA4-four", () => Show(a.Concat(b).Concat(lb).Concat(a).Where(x => x > 3).ToList()));
        Outcome("bA4-upstream-where", () => Show(a.Where(x => x > 1).Concat(lb).Where(x => x != 4).ToArray()));
        Outcome("bA4-upstream-select-type", () => Show(a.Select(x => x.ToString()).Concat(new[] { "z" }).Where(s => s.Length > 0).ToArray()));
        Outcome("bA4-upstream-select-operand-where", () => Show(la.Select(x => x * 2).Concat(new List<int> { 1, 2 }).Where(x => x > 1).ToArray()));
        Outcome("bA4-first-pred", () => Show(a.Concat(lb).Where(x => true).First(x => x == 7)));
        Outcome("bA4-all", () => Show(a.Concat(lb).Where(x => true).All(x => x < 100)));
        Outcome("bA4-aggregate", () => Show(a.Concat(lb).Where(x => true).Aggregate(0, (s, x) => s * 2 + x)));
        Outcome("bA4-direct-sum", () => Show(la.Concat(lb).Sum()));
        Outcome("bA4-direct-max", () => Show(a.Concat(lb).Max()));
        Outcome("bA4-direct-count-pred", () => Show(a.Concat(lb).Count(x => x > 1)));
        Outcome("bA4-direct-toarray-hashset", () => Show(a.Concat(lb).ToHashSet().Count));
        Outcome("bA4-empty-first", () => Show(new List<int>().Concat(lb).Where(x => true).ToArray()));
        Outcome("bA4-empty-second", () => Show(la.Concat(new List<int>()).Where(x => true).ToArray()));
        Outcome("bA4-null-second", () => Show(a.Concat((IEnumerable<int>)null!).Where(x => true).ToArray()));
        Outcome("bA4-null-first", () => Show(((List<int>)null!).Concat(lb).Where(x => true).ToArray()));
        Outcome("bA4-traced-both", () => { var t = new TracedSource<int>("t", 1, 2); var u = new TracedSource<int>("u", 3); var r = Show(t.Concat(u).Where(x => true).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA4-traced-second-not-reached", () => { var t = new TracedSource<int>("t", 1, 2); var u = new TracedSource<int>("u", 3); var r = Show(t.Concat(u).Where(x => true).First()); return r + "|" + TakeLog(); });
        Outcome("bA4-traced-three", () => { var t = new TracedSource<int>("t", 1); var u = new TracedSource<int>("u", 2); var v = new TracedSource<int>("v", 3); var r = Show(t.Concat(u).Concat(v).Where(x => x > 1).ToList()); return r + "|" + TakeLog(); });
        Outcome("bA4-traced-sum", () => { var t = new TracedSource<int>("t", 1, 2); var u = new TracedSource<int>("u", 3); var r = Show(t.Concat(u).Select(x => x + 1).Sum()); return r + "|" + TakeLog(); });
        Outcome("bA4-list-grows", () => { var l = new List<int>(a); return Show(l.Concat(lb).Where(x => { if (l.Count < 10) l.Add(1); return true; }).ToArray()); });
    }
}
