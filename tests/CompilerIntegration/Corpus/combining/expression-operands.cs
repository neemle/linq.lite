#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 21: operands that are plain expressions (null!, a cast of null, new List<T>(), a collection initializer, new[] { ... }) given to Append, Concat, Zip and Union, the tuple form of Zip, and Union behind a Where.
// An operand that cannot fail and has no effect is evaluated when the helper is called, which is not visible; the BCL's own checks (null second operand, null source) fire at the same calls. Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA21()
    {
        int[] a = { 4, 1, 3, 1, 2 };
        string[] s = { "a", "bb" };
        var la = new List<int>(a);
        var lb = new List<int> { 5, 6, 4 };
        Outcome("bA21-append-null-forgiving", () => Show(s.Append(null!).Where(x => true).Select(x => x == null).ToArray()));
        Outcome("bA21-concat-new-list-empty", () => Show(la.Concat(new List<int>()).Where(x => true).ToArray()));
        Outcome("bA21-concat-new-list-initializer", () => Show(la.Concat(new List<int> { 9, 8 }).Where(x => x > 1).ToList()));
        Outcome("bA21-concat-new-array", () => Show(a.Select(x => x.ToString()).Concat(new[] { "z" }).Where(x => x.Length > 0).ToArray()));
        Outcome("bA21-concat-null-cast", () => Show(la.Concat((IEnumerable<int>)null!).Where(x => true).ToArray()));
        Outcome("bA21-concat-null-cast-source-null", () => Show(((List<int>)null!).Concat((IEnumerable<int>)null!).Where(x => true).ToArray()));
        Outcome("bA21-zip-null-cast", () => Show(la.Zip((IEnumerable<int>)null!, (x, y) => x).Where(x => true).ToArray()));
        Outcome("bA21-zip-new-array", () => Show(la.Zip(new[] { "a", "b", "c" }, (x, t) => t + x).Where(x => true).ToArray()));
        Outcome("bA21-zip-tuple-where-select", () => Show(la.Zip(lb).Where(p => true).Select(p => p.First * p.Second).ToArray()));
        Outcome("bA21-zip-tuple-all", () => Show(la.Zip(lb).All(p => p.First >= 0)));
        Outcome("bA21-zip-tuple-first-pred", () => Show(la.Zip(lb).First(p => p.Second > 5)));
        Outcome("bA21-zip-tuple-skip", () => Show(la.Zip(lb).Skip(1).Where(p => true).Select(p => p.First + p.Second).ToArray()));
        Outcome("bA21-zip-tuple-array-operand", () => Show(a.Zip(new[] { 7, 8 }).Where(p => true).Select(p => p.Second).ToArray()));
        Outcome("bA21-zip-tuple-null", () => Show(la.Zip((IEnumerable<int>)null!).Where(p => true).ToArray()));
        Outcome("bA21-union-upstream-where", () => Show(a.Where(x => x > 1).Union(lb).Where(x => x != 7).ToArray()));
        Outcome("bA21-union-upstream-select", () => Show(la.Select(x => x * 2).Union(lb).Where(x => true).ToList()));
        Outcome("bA21-union-upstream-where-sum", () => Show(a.Where(x => x > 1).Union(lb).Where(x => true).Sum()));
        Outcome("bA21-unionby-upstream-where", () => Show(a.Where(x => x > 1).UnionBy(lb, x => x % 3).Where(x => true).ToArray()));
        Outcome("bA21-union-upstream-traced", () => { var t = new TracedSource<int>("t", 1, 2, 2, 3); var r = Show(t.Where(x => x > 1).Union(lb).Where(x => true).ToArray()); return r + "|" + TakeLog(); });
    }
}
