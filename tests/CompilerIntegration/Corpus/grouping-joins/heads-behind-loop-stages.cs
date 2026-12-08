#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C25 (stream C): joins and GroupBy behind other loop stages. A second join behind Take and Skip of a first join, GroupBy over a plain GroupBy (Lookup.Create reads the whole group iterator: the first lookup is complete before the
// second key selector runs), GroupBy followed by SelectMany, Distinct in front of a join followed by SelectMany. The differential run compares results, exceptions and logs.
internal static partial class Program
{
    [CorpusEntry] static void BatchC25()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        int[] c = { 5, 5, 1, 2, 7, 13, 41, 31 };
        Outcome("c25-join-take-join", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Take(4).Join(c, x => T("ok2", x), y => T("ik2", y), (x, y) => T("rs2", x * 10 + y)).ToArray())); Value("c25-join-take-join-log", TakeLog());
        Outcome("c25-join-skip-join", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Skip(3).Join(c, x => T("ok2", x % 7), y => T("ik2", y), (x, y) => T("rs2", x * 10 + y)).ToList())); Value("c25-join-skip-join-log", TakeLog());
        Outcome("c25-join-take-join-first", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Take(5).Join(c, x => T("ok2", x % 5), y => T("ik2", y), (x, y) => T("rs2", x * 10 + y)).First())); Value("c25-join-take-join-first-log", TakeLog());
        Outcome("c25-join-take-join-count", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Take(6).Join(c, x => T("ok2", x % 5), y => T("ik2", y), (x, y) => T("rs2", x * 10 + y)).Count())); Value("c25-join-take-join-count-log", TakeLog());
        Outcome("c25-join-take0-join", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Take(0).Join(c, x => T("ok2", x), y => T("ik2", y), (x, y) => T("rs2", x * 10 + y)).ToArray())); Value("c25-join-take0-join-log", TakeLog());
        Outcome("c25-join-where-take-leftjoin", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Where(v => T("w", v) > 15).Take(3).LeftJoin(c, x => T("ok2", x % 5), y => T("ik2", y), (x, y) => T("rs2", x * 10 + y)).ToArray())); Value("c25-join-where-take-leftjoin-log", TakeLog());
        Outcome("c25-join-take-join-empty", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).Take(4).Join(Array.Empty<int>(), x => T("ok2", x), y => T("ik2", y), (x, y) => T("rs2", x * 10 + y)).ToArray())); Value("c25-join-take-join-empty-log", TakeLog());
        Outcome("c25-gb-groupby", () => Show(a.GroupBy(x => T("k", x % 3)).GroupBy(g => T("gk", g.Count())).Select(h => h.Key + ":" + h.Count()).ToArray())); Value("c25-gb-groupby-log", TakeLog());
        Outcome("c25-gb-groupby-element", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 2)).GroupBy(g => T("gk", g.Count()), g => T("ge", g.Key)).Select(h => h.Key + ":" + h.Sum()).ToList())); Value("c25-gb-groupby-element-log", TakeLog());
        Outcome("c25-gb-groupby-count", () => Show(a.GroupBy(x => T("k", x % 3)).GroupBy(g => T("gk", g.Count())).Count())); Value("c25-gb-groupby-count-log", TakeLog());
        Outcome("c25-gb-groupby-first", () => Show(a.GroupBy(x => T("k", x % 3)).GroupBy(g => T("gk", g.Count())).First().Key)); Value("c25-gb-groupby-first-log", TakeLog());
        Outcome("c25-where-gb-groupby", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).GroupBy(g => T("gk", g.Key % 2)).Select(h => h.Key + ":" + h.Count()).ToArray())); Value("c25-where-gb-groupby-log", TakeLog());
        Outcome("c25-gb-groupby-empty", () => Show(Array.Empty<int>().GroupBy(x => T("k", x % 3)).GroupBy(g => T("gk", g.Count())).Select(h => h.Key).ToArray())); Value("c25-gb-groupby-empty-log", TakeLog());
        Outcome("c25-gb-selectmany", () => Show(a.GroupBy(x => T("k", x % 3)).SelectMany(g => g).ToArray())); Value("c25-gb-selectmany-log", TakeLog());
        Outcome("c25-gb-selectmany-result", () => Show(a.GroupBy(x => T("k", x % 3)).SelectMany(g => g, (g, x) => T("r", g.Key * 100 + x)).ToList())); Value("c25-gb-selectmany-result-log", TakeLog());
        Outcome("c25-gb-selectmany-count", () => Show(a.GroupBy(x => T("k", x % 3)).SelectMany(g => g.Select(v => T("in", v))).Count())); Value("c25-gb-selectmany-count-log", TakeLog());
        Outcome("c25-gb-select-selectmany-first", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("gs", g.Key)).SelectMany(k => new[] { k, k + 10 }).First())); Value("c25-gb-select-selectmany-first-log", TakeLog());
        Outcome("c25-distinct-join-selectmany", () => Show(a.Distinct().Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).SelectMany(v => new[] { v, v + 1 }).ToArray())); Value("c25-distinct-join-selectmany-log", TakeLog());
        Outcome("c25-skip-join-selectmany", () => Show(a.Skip(2).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).SelectMany(v => new[] { v, v + 1 }).Count())); Value("c25-skip-join-selectmany-log", TakeLog());
        Outcome("c25-gb-select-take-last", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("gs", g.Key * 10)).Take(2).Last())); Value("c25-gb-select-take-last-log", TakeLog());
        Outcome("c25-join-selectmany-join", () => Show(a.Join(b, x => T("ok1", x), y => T("ik1", y), (x, y) => T("rs1", x * 10 + y)).SelectMany(v => new[] { v }).Join(c, x => T("ok2", x), z => T("ik2", z), (x, z) => T("rs2", x + z)).ToArray())); Value("c25-join-selectmany-join-log", TakeLog());
        Outcome("c25-gb-select-select-take-last", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("gs1", g.Key * 10)).Select(v => T("gs2", v + 1)).Take(2).Last())); Value("c25-gb-select-select-take-last-log", TakeLog());
        Outcome("c25-gb-take-select-last", () => Show(a.GroupBy(x => T("k", x % 3)).Take(2).Select(g => T("gs", g.Key * 10)).Last())); Value("c25-gb-take-select-last-log", TakeLog());
        Outcome("c25-gb-select-take-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("gs", g.Key * 10)).Take(9).LastOrDefault())); Value("c25-gb-select-take-lastordefault-log", TakeLog());
        Outcome("c25-gb-select-take0-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("gs", g.Key * 10)).Take(0).LastOrDefault(-1))); Value("c25-gb-select-take0-lastordefault-log", TakeLog());
        Outcome("c25-gb-select-take-take-last", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("gs", g.Sum())).Take(3).Take(2).Last())); Value("c25-gb-select-take-take-last-log", TakeLog());
        Outcome("c25-gb-select-take-last-empty", () => Show(Array.Empty<int>().GroupBy(x => T("k", x % 3)).Select(g => T("gs", g.Key)).Take(2).LastOrDefault())); Value("c25-gb-select-take-last-empty-log", TakeLog());
    }
}
