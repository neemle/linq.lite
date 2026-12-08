#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C18 (stream C): a join or GroupBy after a join that sits behind SelectMany, Last and ElementAt of a SelectMany chain (SelectManySingleSelectorIterator has no TryGetLast of its own: the chain is read forward), and Concat
// after a join followed by another loop-opening stage. The differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC18()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        int[] c = { 5, 5, 1, 2, 7, 13, 41, 31, 3 };
        Outcome("c18-sm-join-join", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Join(c, x => T("ok2", x), z => T("ik2", z), (x, z) => T("rs2", x + z)).ToArray())); Value("c18-sm-join-join-log", TakeLog());
        Outcome("c18-sm-join-leftjoin", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).LeftJoin(c, x => T("ok2", x), z => T("ik2", z), (x, z) => T("rs2", x + z)).ToArray())); Value("c18-sm-join-leftjoin-log", TakeLog());
        Outcome("c18-sm-join-groupjoin", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).GroupJoin(c, x => T("ok2", x), z => T("ik2", z), (x, zs) => T("rs2", x + zs.Count())).ToArray())); Value("c18-sm-join-groupjoin-log", TakeLog());
        Outcome("c18-sm-join-join-count", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Join(c, x => T("ok2", x), z => T("ik2", z), (x, z) => T("rs2", x + z)).Count())); Value("c18-sm-join-join-count-log", TakeLog());
        Outcome("c18-sm-join-join-first", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Join(c, x => T("ok2", x), z => T("ik2", z), (x, z) => T("rs2", x + z)).First())); Value("c18-sm-join-join-first-log", TakeLog());
        Outcome("c18-where-sm-join-join", () => Show(a.Where(x => T("w", x) > 1).SelectMany(x => new[] { x, x + 1 }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Join(c, x => T("ok2", x), z => T("ik2", z), (x, z) => T("rs2", x + z)).ToArray())); Value("c18-where-sm-join-join-log", TakeLog());
        Outcome("c18-sm-join-groupby", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).GroupBy(v => T("gk", v % 3)).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c18-sm-join-groupby-log", TakeLog());
        Outcome("c18-sm-join-groupby-count", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).GroupBy(v => T("gk", v % 3)).Count())); Value("c18-sm-join-groupby-count-log", TakeLog());
        Outcome("c18-sm-join-where-groupby", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Where(v => T("w", v) > 20).GroupBy(v => T("gk", v % 3)).Select(g => g.Key).ToArray())); Value("c18-sm-join-where-groupby-log", TakeLog());
        Outcome("c18-sm-join-groupby-empty-inner", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(Array.Empty<int>(), x => T("ok1", x), y => T("ik1", y), (x, y) => x + y).GroupBy(v => v).Count())); Value("c18-sm-join-groupby-empty-inner-log", TakeLog());
        Outcome("c18-sm-join-join-empty-inner2", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Join(Array.Empty<int>(), x => T("ok2", x), z => T("ik2", z), (x, z) => x + z).ToArray())); Value("c18-sm-join-join-empty-inner2-log", TakeLog());
        Outcome("c18-traced-sm-join-join", () => Show(new TracedSource<int>("src", 3, 1, 2).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Join(c, x => T("ok2", x), z => T("ik2", z), (x, z) => T("rs2", x + z)).ToArray())); Value("c18-traced-sm-join-join-log", TakeLog());
        Outcome("c18-sm-last", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Last())); Value("c18-sm-last-log", TakeLog());
        Outcome("c18-sm-lastordefault", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).LastOrDefault())); Value("c18-sm-lastordefault-log", TakeLog());
        Outcome("c18-sm-last-empty", () => Show(a.Where(x => x > 100).SelectMany(x => new[] { x }).LastOrDefault())); Value("c18-sm-last-empty-log", TakeLog());
        Outcome("c18-sm-last-take", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(5).Last())); Value("c18-sm-last-take-log", TakeLog());
        Outcome("c18-sm-last-take-more", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(100).Last())); Value("c18-sm-last-take-more-log", TakeLog());
        Outcome("c18-sm-last-where", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Where(v => T("w", v) > 2).Last())); Value("c18-sm-last-where-log", TakeLog());
        Outcome("c18-sm-last-where-take", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Where(v => T("w", v) > 2).Take(3).Last())); Value("c18-sm-last-where-take-log", TakeLog());
        Outcome("c18-where-sm-last", () => Show(a.Where(x => T("w0", x) > 1).SelectMany(x => new[] { x, x + 1 }).Last())); Value("c18-where-sm-last-log", TakeLog());
        Outcome("c18-select-sm-last", () => Show(a.Select(x => T("s", x + 1)).SelectMany(x => new[] { x, x + 1 }).Last())); Value("c18-select-sm-last-log", TakeLog());
        Outcome("c18-sm-sm-last", () => Show(a.SelectMany(x => new[] { x, x + 1 }).SelectMany(y => new[] { y, y * 2 }).Last())); Value("c18-sm-sm-last-log", TakeLog());
        Outcome("c18-sm-select-last", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Select(v => T("s", v * 2)).Last())); Value("c18-sm-select-last-log", TakeLog());
        Outcome("c18-sm-elementat", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).ElementAt(3))); Value("c18-sm-elementat-log", TakeLog());
        Outcome("c18-sm-elementat0", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).ElementAt(0))); Value("c18-sm-elementat0-log", TakeLog());
        Outcome("c18-sm-elementatordefault-far", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).ElementAtOrDefault(100))); Value("c18-sm-elementatordefault-far-log", TakeLog());
        Outcome("c18-sm-elementat-throws", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).ElementAt(100))); Value("c18-sm-elementat-throws-log", TakeLog());
        Outcome("c18-sm-where-elementat", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Where(v => T("w", v) > 2).ElementAt(2))); Value("c18-sm-where-elementat-log", TakeLog());
        Outcome("c18-traced-sm-last", () => Show(new TracedSource<int>("src", 3, 1, 2).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).Last())); Value("c18-traced-sm-last-log", TakeLog());
        Outcome("c18-traced-sm-elementat", () => Show(new TracedSource<int>("src", 3, 1, 2).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).ElementAt(2))); Value("c18-traced-sm-elementat-log", TakeLog());
        Outcome("c18-sm-last-pred", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Last(v => T("p", v) > 3))); Value("c18-sm-last-pred-log", TakeLog());
        Outcome("c18-join-concat-sm", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => x * 10 + y).Concat(c).SelectMany(v => new[] { v, v + 1 }).ToArray())); Value("c18-join-concat-sm-log", TakeLog());
        Outcome("c18-join-concat-sm-count", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => x * 10 + y).Concat(c).SelectMany(v => new[] { T("m", v) }).Count())); Value("c18-join-concat-sm-count-log", TakeLog());
        Outcome("c18-join-concat-where-sm-where", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => x * 10 + y).Concat(c).Where(v => T("w", v) > 3).SelectMany(v => new[] { v, v + 1 }).Where(v => T("w2", v) > 5).ToArray())); Value("c18-join-concat-where-sm-where-log", TakeLog());
        Outcome("c18-join-where-concat-sm", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => x * 10 + y).Where(v => T("w0", v) > 10).Concat(c).SelectMany(v => new[] { v, v * 2 }).ToArray())); Value("c18-join-where-concat-sm-log", TakeLog());
        Outcome("c18-join-concat-sm-sm", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => x * 10 + y).Concat(c).SelectMany(v => new[] { v, v + 1 }).SelectMany(w => new[] { w }).ToArray())); Value("c18-join-concat-sm-sm-log", TakeLog());
        Outcome("c18-join-concat-sm-first", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => x * 10 + y).Concat(c).SelectMany(v => new[] { v, v + 1 }).First())); Value("c18-join-concat-sm-first-log", TakeLog());
    }
}
