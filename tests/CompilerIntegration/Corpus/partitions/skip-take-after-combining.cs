#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 8: Skip and Take after Concat, Union, UnionBy and Zip. None of those iterators overrides Skip or Take (Concat.cs, Union.cs; Zip is a plain iterator), so the BCL wraps them in
// IEnumerableSkipTakeIterator (Iterator.SpeedOpt.cs, SkipTake.SpeedOpt.cs): the enumerator of the source is taken at the first MoveNext, the skipped elements are read with MoveNext, and nothing is read
// past the last taken one. A traced source logs the life of its enumerator. Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA8()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        Outcome("bA8-concat-skip", () => Show(a.Concat(lb).Skip(3).ToArray()));
        Outcome("bA8-concat-take", () => Show(a.Concat(lb).Take(9).ToList()));
        Outcome("bA8-concat-skip-take", () => Show(la.Concat(b).Skip(2).Take(6).ToArray()));
        Outcome("bA8-concat-take-skip", () => Show(la.Concat(lb).Take(8).Skip(3).ToList()));
        Outcome("bA8-concat-skip-beyond", () => Show(a.Concat(lb).Skip(50).ToArray()));
        Outcome("bA8-concat-skip-zero", () => Show(a.Concat(lb).Skip(0).ToArray()));
        Outcome("bA8-concat-skip-negative", () => Show(a.Concat(lb).Skip(-3).ToArray()));
        Outcome("bA8-concat-take-zero", () => Show(a.Concat(lb).Take(0).ToArray()));
        Outcome("bA8-concat-take-negative", () => Show(a.Concat(lb).Take(-2).ToArray()));
        Outcome("bA8-concat-where-skip", () => Show(a.Concat(lb).Where(x => x > 1).Skip(2).ToArray()));
        Outcome("bA8-concat-skip-where", () => Show(a.Concat(lb).Skip(2).Where(x => x > 1).Take(3).ToArray()));
        Outcome("bA8-concat-take-sum", () => Show(a.Concat(lb).Take(4).Sum()));
        Outcome("bA8-concat-skip-max", () => Show(la.Concat(lb).Skip(1).Max()));
        Outcome("bA8-concat-skip-all", () => Show(la.Concat(lb).Skip(1).Take(5).All(x => x > 0)));
        Outcome("bA8-concat-take-any-pred", () => Show(la.Concat(lb).Take(3).Any(x => x > 3)));
        Outcome("bA8-concat-skip-first-pred", () => Show(la.Concat(lb).Skip(2).First(x => x > 3)));
        Outcome("bA8-concat-skip-select", () => Show(a.Concat(lb).Skip(2).Select(x => x * 2).Sum()));
        Outcome("bA8-concat-upstream-where", () => Show(a.Where(x => x > 1).Concat(lb).Skip(1).Take(4).ToArray()));
        Outcome("bA8-concat-three", () => Show(a.Concat(lb).Concat(a).Skip(6).Take(9).ToArray()));
        Outcome("bA8-concat-traced-take", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Concat(u).Take(2).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA8-concat-traced-take-boundary", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Concat(u).Take(3).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA8-concat-traced-skip", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Concat(u).Skip(4).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA8-concat-traced-skip-all", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Concat(u).Skip(9).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA8-concat-traced-take-zero", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Concat(u).Take(0).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA8-concat-traced-skip-take", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Concat(u).Skip(2).Take(2).ToList()); return r + "|" + TakeLog(); });
        Outcome("bA8-union-skip", () => Show(a.Union(lb).Skip(2).ToArray()));
        Outcome("bA8-union-take", () => Show(la.Union(b).Take(4).ToList()));
        Outcome("bA8-union-skip-take", () => Show(la.Union(lb).Skip(1).Take(3).ToArray()));
        Outcome("bA8-union-take-where", () => Show(la.Union(lb).Take(5).Where(x => x > 1).ToArray()));
        Outcome("bA8-union-traced-take", () => { var t = new TracedSource<int>("t", 1, 2, 2); var u = new TracedSource<int>("u", 2, 3); var r = Show(t.Union(u).Take(2).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA8-union-traced-skip", () => { var t = new TracedSource<int>("t", 1, 2, 2); var u = new TracedSource<int>("u", 2, 3); var r = Show(t.Union(u).Skip(2).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA8-unionby-skip", () => Show(la.UnionBy(lb, x => x % 4).Skip(1).ToArray()));
        Outcome("bA8-unionby-take-selector-calls", () => { var calls = new List<int>(); var r = Show(la.UnionBy(lb, x => { calls.Add(x); return x % 4; }).Take(2).ToArray()); return r + "|" + string.Join(",", calls); });
        Outcome("bA8-zip-skip", () => Show(la.Zip(lb).Skip(2).ToArray()));
        Outcome("bA8-zip-take", () => Show(la.Zip(lb, (x, y) => x + y).Take(3).ToList()));
        Outcome("bA8-zip-skip-take", () => Show(la.Zip(lb, (x, y) => x * y).Skip(1).Take(2).ToArray()));
        Outcome("bA8-zip-take-sum", () => Show(la.Zip(lb, (x, y) => x - y).Take(4).Sum()));
        Outcome("bA8-zip-traced-take", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5, 6); var r = Show(t.Zip(u, (x, y) => x + y).Take(2).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA8-zip-traced-skip", () => { var t = new TracedSource<int>("t", 1, 2, 3); var u = new TracedSource<int>("u", 4, 5); var r = Show(t.Zip(u, (x, y) => x + y).Skip(1).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA8-null-second", () => Show(la.Concat((IEnumerable<int>)null!).Skip(1).ToArray()));
        Outcome("bA8-deferred", () => { var q = la.Concat(lb).Skip(2).Take(3); la.Add(99); var r = Show(q.ToArray()); la.RemoveAt(la.Count - 1); return r; });
    }
}
