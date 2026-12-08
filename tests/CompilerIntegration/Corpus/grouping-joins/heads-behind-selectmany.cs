#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C16 (stream C): GroupBy, Join, LeftJoin and GroupJoin behind SelectMany. The stages in front of the head open nested loops around the group fill or the join (a stage jumps to the end of the body of its own loop,
// __pfx{level}). The differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC16()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        Outcome("c16-selectmany-groupby-toarray", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).GroupBy(v => T("gk", v % 3)).Select(g => g.Key + ":" + string.Join("+", g)).ToArray())); Value("c16-selectmany-groupby-toarray-log", TakeLog());
        Outcome("c16-selectmany-groupby-count", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).GroupBy(v => T("gk", v % 3)).Count())); Value("c16-selectmany-groupby-count-log", TakeLog());
        Outcome("c16-selectmany-groupby-first", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).GroupBy(v => T("gk", v % 3)).First().Key)); Value("c16-selectmany-groupby-first-log", TakeLog());
        Outcome("c16-selectmany-groupby-element", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).GroupBy(v => T("gk", v % 3), v => T("ge", v * 2)).Select(g => g.Key + ":" + g.Sum()).ToArray())); Value("c16-selectmany-groupby-element-log", TakeLog());
        Outcome("c16-selectmany-groupby-result", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).GroupBy(v => T("gk", v % 3), (k, g) => T("gr", k * 10 + g.Count())).ToArray())); Value("c16-selectmany-groupby-result-log", TakeLog());
        Outcome("c16-selectmany-groupby-where-select", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).GroupBy(v => T("gk", v % 3)).Where(g => T("gw", g.Key) > 0).Select(g => g.Count()).ToArray())); Value("c16-selectmany-groupby-where-select-log", TakeLog());
        Outcome("c16-where-selectmany-groupby", () => Show(a.Where(x => T("w", x) > 1).SelectMany(x => new[] { x, x + 1 }).GroupBy(v => T("gk", v % 2)).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c16-where-selectmany-groupby-log", TakeLog());
        Outcome("c16-selectmany-where-groupby", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Where(v => T("w", v) > 2).GroupBy(v => T("gk", v % 3)).Select(g => g.Key).ToArray())); Value("c16-selectmany-where-groupby-log", TakeLog());
        Outcome("c16-selectmany-selectmany-groupby", () => Show(a.SelectMany(x => new[] { x, x + 1 }).SelectMany(y => new[] { y, y * 2 }).GroupBy(v => v % 4).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c16-selectmany-selectmany-groupby-log", TakeLog());
        Outcome("c16-selectmany-groupby-selectmany", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).GroupBy(v => T("gk", v % 3)).SelectMany(g => g.Select(e => e + g.Key)).ToArray())); Value("c16-selectmany-groupby-selectmany-log", TakeLog());
        Outcome("c16-selectmany-groupby-empty", () => Show(a.SelectMany(x => Array.Empty<int>()).GroupBy(v => T("gk", v)).Count())); Value("c16-selectmany-groupby-empty-log", TakeLog());
        Outcome("c16-traced-selectmany-groupby", () => Show(new TracedSource<int>("src", 3, 1, 2).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).GroupBy(v => T("gk", v % 2)).Select(g => g.Key).ToArray())); Value("c16-traced-selectmany-groupby-log", TakeLog());
        Outcome("c16-selectmany-groupby-take", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).GroupBy(v => T("gk", v % 3)).Take(2).Select(g => g.Key).ToArray())); Value("c16-selectmany-groupby-take-log", TakeLog());
        Outcome("c16-selectmany-groupby-orderby", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).GroupBy(v => T("gk", v % 3)).OrderBy(g => g.Key).Select(g => g.Key).ToArray())); Value("c16-selectmany-groupby-orderby-log", TakeLog());
        Outcome("c16-selectmany-join-toarray", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c16-selectmany-join-toarray-log", TakeLog());
        Outcome("c16-selectmany-join-count", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Count())); Value("c16-selectmany-join-count-log", TakeLog());
        Outcome("c16-selectmany-join-first", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).First())); Value("c16-selectmany-join-first-log", TakeLog());
        Outcome("c16-selectmany-leftjoin", () => Show(a.SelectMany(x => new[] { x, x + 1 }).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c16-selectmany-leftjoin-log", TakeLog());
        Outcome("c16-selectmany-groupjoin", () => Show(a.SelectMany(x => new[] { x, x + 1 }).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToArray())); Value("c16-selectmany-groupjoin-log", TakeLog());
        Outcome("c16-where-selectmany-join", () => Show(a.Where(x => T("w", x) > 1).SelectMany(x => new[] { x, x + 1 }).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c16-where-selectmany-join-log", TakeLog());
        Outcome("c16-selectmany-where-join", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Where(v => T("w", v) > 2).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c16-selectmany-where-join-log", TakeLog());
        Outcome("c16-selectmany-selectmany-join", () => Show(a.SelectMany(x => new[] { x, x + 1 }).SelectMany(y => new[] { y, y * 2 }).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c16-selectmany-selectmany-join-log", TakeLog());
        Outcome("c16-selectmany-join-selectmany", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).SelectMany(v => new[] { v, v + 1 }).ToArray())); Value("c16-selectmany-join-selectmany-log", TakeLog());
        Outcome("c16-selectmany-join-groupby", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).GroupBy(v => T("gk", v % 3)).Select(g => g.Key).ToArray())); Value("c16-selectmany-join-groupby-log", TakeLog());
        Outcome("c16-selectmany-join-empty-inner", () => Show(a.SelectMany(x => new[] { x }).Join(Array.Empty<int>(), x => T("ok", x), y => T("ik", y), (x, y) => x + y).ToArray())); Value("c16-selectmany-join-empty-inner-log", TakeLog());
        Outcome("c16-selectmany-join-empty-outer", () => Show(a.SelectMany(x => Array.Empty<int>()).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c16-selectmany-join-empty-outer-log", TakeLog());
        Outcome("c16-traced-selectmany-join", () => Show(new TracedSource<int>("src", 3, 1, 2).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c16-traced-selectmany-join-log", TakeLog());
        Outcome("c16-selectmany-join-take", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Take(4).ToArray())); Value("c16-selectmany-join-take-log", TakeLog());
        Outcome("c16-q-from-from-group", () => Show((from x in a from y in new[] { x, x + 1 } group y by y % 3 into g select g.Key + ":" + g.Count()).ToArray())); Value("c16-q-from-from-group-log", TakeLog());
        Outcome("c16-q-from-join", () => Show((from x in a from y in new[] { x, x + 1 } join z in b on y equals z select x + z).ToArray()));
    }
}
