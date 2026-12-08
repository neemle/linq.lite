#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C10 (stream C): Last of Take over a GroupBy, Join, LeftJoin or GroupJoin head (IEnumerableSkipTakeIterator.TryGetLast reads the iterator in front forward, at most Take elements). The differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC10()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        Outcome("c10-gb-result-take-last", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 10 + g.Count())).Take(2).Last())); Value("c10-gb-result-take-last-log", TakeLog());
        Outcome("c10-gb-result-take-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 10 + g.Count())).Take(2).LastOrDefault())); Value("c10-gb-result-take-lastordefault-log", TakeLog());
        Outcome("c10-gb-result-take-last-big", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 10 + g.Count())).Take(10).Last())); Value("c10-gb-result-take-last-big-log", TakeLog());
        Outcome("c10-gb-result-take0-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 10 + g.Count())).Take(0).LastOrDefault(-1))); Value("c10-gb-result-take0-lastordefault-log", TakeLog());
        Outcome("c10-gb-take-last", () => Show(a.GroupBy(x => T("k", x % 3)).Take(2).Last().Key)); Value("c10-gb-take-last-log", TakeLog());
        Outcome("c10-gb-where-take-last", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("gw", g.Key) > 0).Take(2).Last().Key)); Value("c10-gb-where-take-last-log", TakeLog());
        Outcome("c10-gb-select-take-last", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("gs", g.Key * 10)).Take(2).Last())); Value("c10-gb-select-take-last-log", TakeLog());
        Outcome("c10-gb-take-last-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Take(3).Last(g => T("p", g.Key) < 2).Key)); Value("c10-gb-take-last-pred-log", TakeLog());
        Outcome("c10-gb-take-take-last", () => Show(a.GroupBy(x => T("k", x % 3)).Take(3).Take(2).Last().Key)); Value("c10-gb-take-take-last-log", TakeLog());
        Outcome("c10-gb-empty-take-last", () => Show(Array.Empty<int>().GroupBy(x => T("k", x)).Take(2).Last())); Value("c10-gb-empty-take-last-log", TakeLog());
        Outcome("c10-join-take-last", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(3).Last())); Value("c10-join-take-last-log", TakeLog());
        Outcome("c10-join-take-lastordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(2).LastOrDefault())); Value("c10-join-take-lastordefault-log", TakeLog());
        Outcome("c10-leftjoin-take-last", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(4).Last())); Value("c10-leftjoin-take-last-log", TakeLog());
        Outcome("c10-groupjoin-take-last", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 100 + ys.Count())).Take(3).Last())); Value("c10-groupjoin-take-last-log", TakeLog());
        Outcome("c10-gb-orderby-first", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).First().Key)); Value("c10-gb-orderby-first-log", TakeLog());
        Outcome("c10-gb-orderbydesc-first", () => Show(a.GroupBy(x => T("k", x % 3)).OrderByDescending(g => T("ok", g.Key)).First().Key)); Value("c10-gb-orderbydesc-first-log", TakeLog());
        Outcome("c10-gb-orderby-last", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).Last().Key)); Value("c10-gb-orderby-last-log", TakeLog());
        Outcome("c10-gb-orderby-firstordefault", () => Show(a.Where(x => x > 100).GroupBy(x => T("k", x)).OrderBy(g => T("ok", g.Key)).FirstOrDefault())); Value("c10-gb-orderby-firstordefault-log", TakeLog());
        Outcome("c10-gb-orderby-tb-first", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Count() % 2)).ThenBy(g => T("tk", g.Key)).First().Key)); Value("c10-gb-orderby-tb-first-log", TakeLog());
        Outcome("c10-gb-orderby-elementat0", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).ElementAt(0).Key)); Value("c10-gb-orderby-elementat0-log", TakeLog());
        Outcome("c10-gb-orderby-elementat2", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).ElementAt(2).Key)); Value("c10-gb-orderby-elementat2-log", TakeLog());
        Outcome("c10-gb-orderby-count", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).Count())); Value("c10-gb-orderby-count-log", TakeLog());
        Outcome("c10-gb-orderby-any", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).Any())); Value("c10-gb-orderby-any-log", TakeLog());
        Outcome("c10-gb-orderby-contains", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).Select(g => g.Key).Contains(2))); Value("c10-gb-orderby-contains-log", TakeLog());
        Outcome("c10-gb-element-orderby-first", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 2)).OrderBy(g => T("ok", g.Key)).First().Sum())); Value("c10-gb-element-orderby-first-log", TakeLog());
        Outcome("c10-gb-orderby-select-first", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).Select(g => T("s", g.Count())).First())); Value("c10-gb-orderby-select-first-log", TakeLog());
        Outcome("c10-q-group-into-orderby-first", () => Show((from x in a group x by T("k", x % 3) into g orderby g.Key select g.Key).First())); Value("c10-q-group-into-orderby-first-log", TakeLog());
        Outcome("c10-q-group-into-orderby-last", () => Show((from x in a group x by T("k", x % 3) into g orderby g.Key select g.Key).Last())); Value("c10-q-group-into-orderby-last-log", TakeLog());
        Outcome("c10-q-group-into-orderby-count", () => Show((from x in a group x by T("k", x % 3) into g orderby g.Key select g.Key).Count())); Value("c10-q-group-into-orderby-count-log", TakeLog());
    }
}
