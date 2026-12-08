#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C17 (stream C): Concat after a Join, LeftJoin or GroupJoin. The ConcatIterator reads the join to its end and then the second sequence; the stages and the terminal after the Concat run for both (the code is emitted for both
// loops). The differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC17()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        int[] c = { 5, 5, 1, 2, 7, 13, 41, 31, 3 };
        Outcome("c17-join-concat-toarray", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).ToArray())); Value("c17-join-concat-toarray-log", TakeLog());
        Outcome("c17-join-concat-tolist", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).ToList())); Value("c17-join-concat-tolist-log", TakeLog());
        Outcome("c17-join-concat-count", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Count())); Value("c17-join-concat-count-log", TakeLog());
        Outcome("c17-join-concat-any", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Any())); Value("c17-join-concat-any-log", TakeLog());
        Outcome("c17-join-concat-first", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).First())); Value("c17-join-concat-first-log", TakeLog());
        Outcome("c17-join-concat-sum", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Sum())); Value("c17-join-concat-sum-log", TakeLog());
        Outcome("c17-join-concat-contains", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Contains(2))); Value("c17-join-concat-contains-log", TakeLog());
        Outcome("c17-join-concat-tohashset", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).ToHashSet().Count)); Value("c17-join-concat-tohashset-log", TakeLog());
        Outcome("c17-join-concat-where", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Where(v => T("w", v) > 3).ToArray())); Value("c17-join-concat-where-log", TakeLog());
        Outcome("c17-join-concat-select", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Select(v => T("s", v + 1)).ToArray())); Value("c17-join-concat-select-log", TakeLog());
        Outcome("c17-join-where-concat", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Where(v => T("w", v) > 10).Concat(c).ToArray())); Value("c17-join-where-concat-log", TakeLog());
        Outcome("c17-join-select-concat-where", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Select(v => T("s", v + 1)).Concat(c).Where(v => T("w", v) > 3).ToArray())); Value("c17-join-select-concat-where-log", TakeLog());
        Outcome("c17-join-concat-list", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(new List<int>(c)).ToArray())); Value("c17-join-concat-list-log", TakeLog());
        Outcome("c17-where-join-concat", () => Show(a.Where(x => T("w0", x) > 1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).ToArray())); Value("c17-where-join-concat-log", TakeLog());
        Outcome("c17-leftjoin-concat-toarray", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).ToArray())); Value("c17-leftjoin-concat-toarray-log", TakeLog());
        Outcome("c17-leftjoin-concat-tolist", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).ToList())); Value("c17-leftjoin-concat-tolist-log", TakeLog());
        Outcome("c17-leftjoin-concat-count", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Count())); Value("c17-leftjoin-concat-count-log", TakeLog());
        Outcome("c17-leftjoin-concat-any", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Any())); Value("c17-leftjoin-concat-any-log", TakeLog());
        Outcome("c17-leftjoin-concat-first", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).First())); Value("c17-leftjoin-concat-first-log", TakeLog());
        Outcome("c17-leftjoin-concat-sum", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Sum())); Value("c17-leftjoin-concat-sum-log", TakeLog());
        Outcome("c17-leftjoin-concat-contains", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Contains(2))); Value("c17-leftjoin-concat-contains-log", TakeLog());
        Outcome("c17-leftjoin-concat-tohashset", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).ToHashSet().Count)); Value("c17-leftjoin-concat-tohashset-log", TakeLog());
        Outcome("c17-leftjoin-concat-where", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Where(v => T("w", v) > 3).ToArray())); Value("c17-leftjoin-concat-where-log", TakeLog());
        Outcome("c17-leftjoin-concat-select", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Select(v => T("s", v + 1)).ToArray())); Value("c17-leftjoin-concat-select-log", TakeLog());
        Outcome("c17-leftjoin-where-concat", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Where(v => T("w", v) > 10).Concat(c).ToArray())); Value("c17-leftjoin-where-concat-log", TakeLog());
        Outcome("c17-leftjoin-select-concat-where", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Select(v => T("s", v + 1)).Concat(c).Where(v => T("w", v) > 3).ToArray())); Value("c17-leftjoin-select-concat-where-log", TakeLog());
        Outcome("c17-leftjoin-concat-list", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(new List<int>(c)).ToArray())); Value("c17-leftjoin-concat-list-log", TakeLog());
        Outcome("c17-where-leftjoin-concat", () => Show(a.Where(x => T("w0", x) > 1).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).ToArray())); Value("c17-where-leftjoin-concat-log", TakeLog());
        Outcome("c17-groupjoin-concat-toarray", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).ToArray())); Value("c17-groupjoin-concat-toarray-log", TakeLog());
        Outcome("c17-groupjoin-concat-tolist", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).ToList())); Value("c17-groupjoin-concat-tolist-log", TakeLog());
        Outcome("c17-groupjoin-concat-count", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).Count())); Value("c17-groupjoin-concat-count-log", TakeLog());
        Outcome("c17-groupjoin-concat-any", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).Any())); Value("c17-groupjoin-concat-any-log", TakeLog());
        Outcome("c17-groupjoin-concat-first", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).First())); Value("c17-groupjoin-concat-first-log", TakeLog());
        Outcome("c17-groupjoin-concat-sum", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).Sum())); Value("c17-groupjoin-concat-sum-log", TakeLog());
        Outcome("c17-groupjoin-concat-contains", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).Contains(2))); Value("c17-groupjoin-concat-contains-log", TakeLog());
        Outcome("c17-groupjoin-concat-tohashset", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).ToHashSet().Count)); Value("c17-groupjoin-concat-tohashset-log", TakeLog());
        Outcome("c17-groupjoin-concat-where", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).Where(v => T("w", v) > 3).ToArray())); Value("c17-groupjoin-concat-where-log", TakeLog());
        Outcome("c17-groupjoin-concat-select", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).Select(v => T("s", v + 1)).ToArray())); Value("c17-groupjoin-concat-select-log", TakeLog());
        Outcome("c17-groupjoin-where-concat", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Where(v => T("w", v) > 10).Concat(c).ToArray())); Value("c17-groupjoin-where-concat-log", TakeLog());
        Outcome("c17-groupjoin-select-concat-where", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Select(v => T("s", v + 1)).Concat(c).Where(v => T("w", v) > 3).ToArray())); Value("c17-groupjoin-select-concat-where-log", TakeLog());
        Outcome("c17-groupjoin-concat-list", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(new List<int>(c)).ToArray())); Value("c17-groupjoin-concat-list-log", TakeLog());
        Outcome("c17-where-groupjoin-concat", () => Show(a.Where(x => T("w0", x) > 1).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Concat(c).ToArray())); Value("c17-where-groupjoin-concat-log", TakeLog());
        Outcome("c17-join-concat-first-from-second", () => Show(a.Join(Array.Empty<int>(), x => T("ok", x), y => T("ik", y), (x, y) => x + y).Concat(c).First())); Value("c17-join-concat-first-from-second-log", TakeLog());
        Outcome("c17-join-concat-empty-inner", () => Show(a.Join(Array.Empty<int>(), x => T("ok", x), y => T("ik", y), (x, y) => x + y).Concat(c).ToArray())); Value("c17-join-concat-empty-inner-log", TakeLog());
        Outcome("c17-join-concat-empty-second", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(Array.Empty<int>()).ToArray())); Value("c17-join-concat-empty-second-log", TakeLog());
        Outcome("c17-join-concat-both-empty", () => Show(Array.Empty<int>().Join(b, x => x, y => y, (x, y) => x + y).Concat(Array.Empty<int>()).Any())); Value("c17-join-concat-both-empty-log", TakeLog());
        Outcome("c17-join-concat-null-second", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat((int[])null!).ToArray()));
        Outcome("c17-traced-join-concat", () => Show(new TracedSource<int>("src", 3, 1, 2).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).ToArray())); Value("c17-traced-join-concat-log", TakeLog());
        Outcome("c17-join-concat-throws", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Select(v => v == 5 ? throw new InvalidOperationException("c") : v).ToArray())); Value("c17-join-concat-throws-log", TakeLog());
        Outcome("c17-join-concat-min", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Min())); Value("c17-join-concat-min-log", TakeLog());
        Outcome("c17-join-concat-aggregate", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).Aggregate(0, (acc, v) => acc * 3 + v))); Value("c17-join-concat-aggregate-log", TakeLog());
        Outcome("c17-join-concat-all", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Concat(c).All(v => T("p", v) > 0))); Value("c17-join-concat-all-log", TakeLog());
        Outcome("c17-q-join-concat", () => Show((from x in a join y in b on x equals y select x + y).Concat(c).ToArray()));
    }
}
