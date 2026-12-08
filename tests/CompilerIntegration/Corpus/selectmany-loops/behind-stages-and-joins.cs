#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C13 (stream C): SelectMany behind Where and Select stages, behind one or two joins, and several SelectMany in a row (nested loops: a stage jumps to the end of the loop body it is in). The differential (Baseline against
// Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC13()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        int[] c = { 5, 5, 1, 2, 7, 13, 41, 31, 3 };
        Outcome("c13-join-selectmany-toarray", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).ToArray())); Value("c13-join-selectmany-toarray-log", TakeLog());
        Outcome("c13-join-selectmany-tolist", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).ToList())); Value("c13-join-selectmany-tolist-log", TakeLog());
        Outcome("c13-join-selectmany-count", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Count())); Value("c13-join-selectmany-count-log", TakeLog());
        Outcome("c13-join-selectmany-any", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Any())); Value("c13-join-selectmany-any-log", TakeLog());
        Outcome("c13-join-selectmany-first", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).First())); Value("c13-join-selectmany-first-log", TakeLog());
        Outcome("c13-join-selectmany-sum", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Sum())); Value("c13-join-selectmany-sum-log", TakeLog());
        Outcome("c13-join-selectmany-contains", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Contains(41))); Value("c13-join-selectmany-contains-log", TakeLog());
        Outcome("c13-join-selectmany-tohashset", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).ToHashSet().Count)); Value("c13-join-selectmany-tohashset-log", TakeLog());
        Outcome("c13-join-selectmany-where", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Where(v => T("w", v) > 20).ToArray())); Value("c13-join-selectmany-where-log", TakeLog());
        Outcome("c13-join-where-selectmany-select", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Where(v => T("w0", v) > 10).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Select(v => T("s", v * 2)).ToArray())); Value("c13-join-where-selectmany-select-log", TakeLog());
        Outcome("c13-join-selectmany-result", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { v, v + 1 }, (v, m) => T("sr", v * 100 + m)).ToArray())); Value("c13-join-selectmany-result-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-toarray", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).ToArray())); Value("c13-leftjoin-selectmany-toarray-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-tolist", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).ToList())); Value("c13-leftjoin-selectmany-tolist-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-count", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Count())); Value("c13-leftjoin-selectmany-count-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-any", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Any())); Value("c13-leftjoin-selectmany-any-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-first", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).First())); Value("c13-leftjoin-selectmany-first-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-sum", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Sum())); Value("c13-leftjoin-selectmany-sum-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-contains", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Contains(41))); Value("c13-leftjoin-selectmany-contains-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-tohashset", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).ToHashSet().Count)); Value("c13-leftjoin-selectmany-tohashset-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-where", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Where(v => T("w", v) > 20).ToArray())); Value("c13-leftjoin-selectmany-where-log", TakeLog());
        Outcome("c13-leftjoin-where-selectmany-select", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Where(v => T("w0", v) > 10).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Select(v => T("s", v * 2)).ToArray())); Value("c13-leftjoin-where-selectmany-select-log", TakeLog());
        Outcome("c13-leftjoin-selectmany-result", () => Show(a.LeftJoin(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { v, v + 1 }, (v, m) => T("sr", v * 100 + m)).ToArray())); Value("c13-leftjoin-selectmany-result-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-toarray", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).ToArray())); Value("c13-groupjoin-selectmany-toarray-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-tolist", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).ToList())); Value("c13-groupjoin-selectmany-tolist-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-count", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Count())); Value("c13-groupjoin-selectmany-count-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-any", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Any())); Value("c13-groupjoin-selectmany-any-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-first", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).First())); Value("c13-groupjoin-selectmany-first-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-sum", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Sum())); Value("c13-groupjoin-selectmany-sum-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-contains", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Contains(41))); Value("c13-groupjoin-selectmany-contains-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-tohashset", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).ToHashSet().Count)); Value("c13-groupjoin-selectmany-tohashset-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-where", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Where(v => T("w", v) > 20).ToArray())); Value("c13-groupjoin-selectmany-where-log", TakeLog());
        Outcome("c13-groupjoin-where-selectmany-select", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).Where(v => T("w0", v) > 10).SelectMany(v => new[] { T("m1", v), T("m2", v + 1) }).Select(v => T("s", v * 2)).ToArray())); Value("c13-groupjoin-where-selectmany-select-log", TakeLog());
        Outcome("c13-groupjoin-selectmany-result", () => Show(a.GroupJoin(b, x => T("ok1", x), y => T("ik1", y), (x, ys) => T("rs1", x * 10 + ys.Count())).SelectMany(v => new[] { v, v + 1 }, (v, m) => T("sr", v * 100 + m)).ToArray())); Value("c13-groupjoin-selectmany-result-log", TakeLog());
        Outcome("c13-selectmany-selectmany", () => Show(a.SelectMany(x => new[] { x, x + 1 }).SelectMany(y => new[] { T("m", y), y * 2 }).ToArray())); Value("c13-selectmany-selectmany-log", TakeLog());
        Outcome("c13-where-selectmany", () => Show(a.Where(x => T("w", x) > 1).SelectMany(x => new[] { x, x + 1 }).ToArray())); Value("c13-where-selectmany-log", TakeLog());
        Outcome("c13-select-selectmany-where", () => Show(a.Select(x => T("s", x + 1)).SelectMany(x => new[] { x, x + 1 }).Where(y => T("w", y) > 3).ToArray())); Value("c13-select-selectmany-where-log", TakeLog());
        Outcome("c13-selectmany-select-selectmany-count", () => Show(a.SelectMany(x => new[] { x, x + 1 }).Select(y => y * 2).SelectMany(y => new[] { y }).Count())); Value("c13-selectmany-select-selectmany-count-log", TakeLog());
        Outcome("c13-selectmany-selectmany-first", () => Show(a.SelectMany(x => new[] { x, x + 1 }).SelectMany(y => new[] { T("m", y), y * 2 }).First())); Value("c13-selectmany-selectmany-first-log", TakeLog());
        Outcome("c13-selectmany-selectmany-any", () => Show(a.SelectMany(x => new int[0]).SelectMany(y => new[] { y }).Any())); Value("c13-selectmany-selectmany-any-log", TakeLog());
        Outcome("c13-where-selectmany-empty-inner", () => Show(a.Where(x => T("w", x) > 1).SelectMany(x => Array.Empty<int>()).ToArray())); Value("c13-where-selectmany-empty-inner-log", TakeLog());
        Outcome("c13-join-selectmany-selectmany", () => Show(a.Join(b, x => x, y => y, (x, y) => x * 10 + y).SelectMany(v => new[] { v, v + 1 }).SelectMany(w => new[] { w, w * 2 }).ToArray())); Value("c13-join-selectmany-selectmany-log", TakeLog());
        Outcome("c13-join-join-selectmany", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => x * 10 + y).Join(c, x => T("ok2", x), z => T("ik2", z), (x, z) => x * 10 + z).SelectMany(v => new[] { v, v + 1 }).ToArray())); Value("c13-join-join-selectmany-log", TakeLog());
        Outcome("c13-join-selectmany-join", () => Show(a.Join(b, x => x, y => y, (x, y) => x * 10 + y).SelectMany(v => new[] { v }).Join(c, x => x, z => z, (x, z) => x + z).ToArray())); Value("c13-join-selectmany-join-log", TakeLog());
        Outcome("c13-join-groupjoin-selectmany", () => Show(a.Join(b, x => x, y => y, (x, y) => x * 10 + y).GroupJoin(c, x => x, z => z, (x, zs) => x + zs.Count()).SelectMany(v => new[] { v, v + 1 }).ToArray())); Value("c13-join-groupjoin-selectmany-log", TakeLog());
        Outcome("c13-traced-selectmany-count", () => Show(new TracedSource<int>("src", 3, 1, 2).Where(x => x > 1).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).Count())); Value("c13-traced-selectmany-count-log", TakeLog());
        Outcome("c13-traced-selectmany-first", () => Show(new TracedSource<int>("src", 3, 1, 2).Where(x => x > 1).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).First())); Value("c13-traced-selectmany-first-log", TakeLog());
        Outcome("c13-traced-selectmany-toarray", () => Show(new TracedSource<int>("src", 3, 1, 2).Select(x => x + 1).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).ToArray())); Value("c13-traced-selectmany-toarray-log", TakeLog());
        Outcome("c13-list-selectmany-list", () => Show(new List<int>(a).Where(x => x > 1).SelectMany(x => new List<int> { x, x }).Count())); Value("c13-list-selectmany-list-log", TakeLog());
        Outcome("c13-selectmany-null-inner", () => Show(a.Where(x => x > 1).SelectMany(x => (int[])null!).ToArray())); Value("c13-selectmany-null-inner-log", TakeLog());
        Outcome("c13-selectmany-throws", () => Show(a.Where(x => x > 1).SelectMany(x => x == 3 ? throw new InvalidOperationException("sm") : new[] { x }).ToArray())); Value("c13-selectmany-throws-log", TakeLog());
        Outcome("c13-q-two-from", () => Show((from x in a where x > 1 from y in b where y == x select x + y).ToArray()));
        Outcome("c13-q-from-from-select", () => Show((from x in a from y in b select x * 10 + y).Take(5).ToArray())); Value("c13-q-from-from-select-log", TakeLog());
        Outcome("c13-q-from-from-where", () => Show((from x in a where T("w1", x) > 1 from y in b where T("w2", y) == x select x + y).ToArray())); Value("c13-q-from-from-where-log", TakeLog());
        Outcome("c13-q-three-from", () => Show((from x in a from y in new[] { x, x + 1 } from z in new[] { y * 2 } select x + y + z).ToArray()));
        Outcome("c13-q-from-let", () => Show((from x in a from y in new[] { x, x + 1 } let w = x * y select w).ToArray()));
        Outcome("c13-q-from-from-orderby", () => Show((from x in a from y in new[] { x, x + 1 } orderby y descending, x select x * 100 + y).ToArray()));
        Outcome("c13-q-from-from-group", () => Show((from x in a from y in new[] { x % 2 } group x by y into g select g.Key + ":" + g.Count()).ToArray()));
        Outcome("c13-q-from-from-count", () => Show((from x in a from y in b where x == y select x).Count()));
        Outcome("c13-q-from-join", () => Show((from x in a from y in new[] { x, x + 1 } join z in b on y equals z select x + z).ToArray()));
        Outcome("c13-q-join-from", () => Show((from x in a join y in b on x equals y from z in new[] { 1, 2 } select x + y + z).ToArray()));
    }
}
