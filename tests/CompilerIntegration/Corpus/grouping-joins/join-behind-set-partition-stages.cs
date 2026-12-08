#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C14 (stream C): a Join, LeftJoin or GroupJoin behind Distinct, DistinctBy, Skip and Take. The JoinIterator reads the iterator in front of it element by element: the set, the skip counter and the take counter work inside
// the loop that drives the join, and the lookup is built when the first element came through. The differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC14()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        int[] c = { 5, 5, 1, 2, 7, 13, 41, 31, 3 };
        Outcome("c14-distinct-join-toarray", () => Show(a.Distinct().Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-distinct-join-toarray-log", TakeLog());
        Outcome("c14-distinct-join-count", () => Show(a.Distinct().Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Count())); Value("c14-distinct-join-count-log", TakeLog());
        Outcome("c14-distinct-join-first", () => Show(a.Distinct().Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).First())); Value("c14-distinct-join-first-log", TakeLog());
        Outcome("c14-skip-join-toarray", () => Show(a.Skip(2).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-skip-join-toarray-log", TakeLog());
        Outcome("c14-skip-join-any", () => Show(a.Skip(2).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Any())); Value("c14-skip-join-any-log", TakeLog());
        Outcome("c14-take-join-toarray", () => Show(a.Take(3).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-take-join-toarray-log", TakeLog());
        Outcome("c14-take-join-first", () => Show(a.Take(3).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).First())); Value("c14-take-join-first-log", TakeLog());
        Outcome("c14-skip-take-join", () => Show(a.Skip(1).Take(4).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToList())); Value("c14-skip-take-join-log", TakeLog());
        Outcome("c14-where-distinct-join", () => Show(a.Where(x => T("w", x) > 1).Distinct().Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-where-distinct-join-log", TakeLog());
        Outcome("c14-select-distinct-join", () => Show(a.Select(x => T("s", x % 3)).Distinct().Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-select-distinct-join-log", TakeLog());
        Outcome("c14-distinctby-join", () => Show(a.DistinctBy(x => T("db", x % 3)).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-distinctby-join-log", TakeLog());
        Outcome("c14-take-where-join", () => Show(a.Take(5).Where(x => T("w", x) > 1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-take-where-join-log", TakeLog());
        Outcome("c14-take-then-take-after-join", () => Show(a.Take(5).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Take(3).ToArray())); Value("c14-take-then-take-after-join-log", TakeLog());
        Outcome("c14-distinct-leftjoin-toarray", () => Show(a.Distinct().LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-distinct-leftjoin-toarray-log", TakeLog());
        Outcome("c14-distinct-leftjoin-count", () => Show(a.Distinct().LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Count())); Value("c14-distinct-leftjoin-count-log", TakeLog());
        Outcome("c14-distinct-leftjoin-first", () => Show(a.Distinct().LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).First())); Value("c14-distinct-leftjoin-first-log", TakeLog());
        Outcome("c14-skip-leftjoin-toarray", () => Show(a.Skip(2).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-skip-leftjoin-toarray-log", TakeLog());
        Outcome("c14-skip-leftjoin-any", () => Show(a.Skip(2).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Any())); Value("c14-skip-leftjoin-any-log", TakeLog());
        Outcome("c14-take-leftjoin-toarray", () => Show(a.Take(3).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-take-leftjoin-toarray-log", TakeLog());
        Outcome("c14-take-leftjoin-first", () => Show(a.Take(3).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).First())); Value("c14-take-leftjoin-first-log", TakeLog());
        Outcome("c14-skip-take-leftjoin", () => Show(a.Skip(1).Take(4).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToList())); Value("c14-skip-take-leftjoin-log", TakeLog());
        Outcome("c14-where-distinct-leftjoin", () => Show(a.Where(x => T("w", x) > 1).Distinct().LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-where-distinct-leftjoin-log", TakeLog());
        Outcome("c14-select-distinct-leftjoin", () => Show(a.Select(x => T("s", x % 3)).Distinct().LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-select-distinct-leftjoin-log", TakeLog());
        Outcome("c14-distinctby-leftjoin", () => Show(a.DistinctBy(x => T("db", x % 3)).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-distinctby-leftjoin-log", TakeLog());
        Outcome("c14-take-where-leftjoin", () => Show(a.Take(5).Where(x => T("w", x) > 1).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-take-where-leftjoin-log", TakeLog());
        Outcome("c14-take-then-take-after-leftjoin", () => Show(a.Take(5).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Take(3).ToArray())); Value("c14-take-then-take-after-leftjoin-log", TakeLog());
        Outcome("c14-distinct-groupjoin-toarray", () => Show(a.Distinct().GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToArray())); Value("c14-distinct-groupjoin-toarray-log", TakeLog());
        Outcome("c14-distinct-groupjoin-count", () => Show(a.Distinct().GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Count())); Value("c14-distinct-groupjoin-count-log", TakeLog());
        Outcome("c14-distinct-groupjoin-first", () => Show(a.Distinct().GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).First())); Value("c14-distinct-groupjoin-first-log", TakeLog());
        Outcome("c14-skip-groupjoin-toarray", () => Show(a.Skip(2).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToArray())); Value("c14-skip-groupjoin-toarray-log", TakeLog());
        Outcome("c14-skip-groupjoin-any", () => Show(a.Skip(2).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Any())); Value("c14-skip-groupjoin-any-log", TakeLog());
        Outcome("c14-take-groupjoin-toarray", () => Show(a.Take(3).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToArray())); Value("c14-take-groupjoin-toarray-log", TakeLog());
        Outcome("c14-take-groupjoin-first", () => Show(a.Take(3).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).First())); Value("c14-take-groupjoin-first-log", TakeLog());
        Outcome("c14-skip-take-groupjoin", () => Show(a.Skip(1).Take(4).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToList())); Value("c14-skip-take-groupjoin-log", TakeLog());
        Outcome("c14-where-distinct-groupjoin", () => Show(a.Where(x => T("w", x) > 1).Distinct().GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToArray())); Value("c14-where-distinct-groupjoin-log", TakeLog());
        Outcome("c14-select-distinct-groupjoin", () => Show(a.Select(x => T("s", x % 3)).Distinct().GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToArray())); Value("c14-select-distinct-groupjoin-log", TakeLog());
        Outcome("c14-distinctby-groupjoin", () => Show(a.DistinctBy(x => T("db", x % 3)).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToArray())); Value("c14-distinctby-groupjoin-log", TakeLog());
        Outcome("c14-take-where-groupjoin", () => Show(a.Take(5).Where(x => T("w", x) > 1).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToArray())); Value("c14-take-where-groupjoin-log", TakeLog());
        Outcome("c14-take-then-take-after-groupjoin", () => Show(a.Take(5).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Take(3).ToArray())); Value("c14-take-then-take-after-groupjoin-log", TakeLog());
        Outcome("c14-take0-join", () => Show(a.Take(0).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-take0-join-log", TakeLog());
        Outcome("c14-skip-all-join", () => Show(a.Skip(100).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-skip-all-join-log", TakeLog());
        Outcome("c14-take-join-empty-inner", () => Show(a.Take(3).Join(Array.Empty<int>(), x => T("ok", x), y => T("ik", y), (x, y) => x + y).ToArray())); Value("c14-take-join-empty-inner-log", TakeLog());
        Outcome("c14-distinct-join-sum", () => Show(a.Distinct().Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Sum())); Value("c14-distinct-join-sum-log", TakeLog());
        Outcome("c14-traced-take-join", () => Show(new TracedSource<int>("src", 3, 1, 2, 4).Take(2).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-traced-take-join-log", TakeLog());
        Outcome("c14-traced-skip-join", () => Show(new TracedSource<int>("src", 3, 1, 2, 4).Skip(1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-traced-skip-join-log", TakeLog());
        Outcome("c14-traced-distinct-join", () => Show(new TracedSource<int>("src", 3, 1, 3, 4).Distinct().Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-traced-distinct-join-log", TakeLog());
        Outcome("c14-list-take-join", () => Show(new List<int>(a).Take(3).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-list-take-join-log", TakeLog());
        Outcome("c14-list-distinct-join", () => Show(new List<int>(a).Distinct().Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c14-list-distinct-join-log", TakeLog());
        Outcome("c14-take-join-join", () => Show(a.Take(3).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => x * 10 + y).Join(c, x => T("ok2", x), z => T("ik2", z), (x, z) => x + z).ToArray())); Value("c14-take-join-join-log", TakeLog());
        Outcome("c14-take-join-groupby", () => Show(a.Take(4).Join(b, x => x, y => y, (x, y) => x * 10 + y).GroupBy(v => v % 3).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c14-take-join-groupby-log", TakeLog());
        Outcome("c14-distinct-join-selectmany", () => Show(a.Distinct().Join(b, x => x, y => y, (x, y) => x * 10 + y).SelectMany(v => new[] { v, v + 1 }).ToArray())); Value("c14-distinct-join-selectmany-log", TakeLog());
        Outcome("c14-skip-join-comparer-distinct", () => Show(a.Distinct(EqualityComparer<int>.Default).Join(b, x => x, y => y, (x, y) => x + y).ToArray())); Value("c14-skip-join-comparer-distinct-log", TakeLog());
        Outcome("c14-q-join-after-take", () => Show((from x in a.Take(4) join y in b on x equals y select x + y).ToArray()));
    }
}
