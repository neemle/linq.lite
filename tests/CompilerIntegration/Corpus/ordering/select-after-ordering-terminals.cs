#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C22 (stream C): terminals behind an ordering that has Select stages after it, and Any over a GroupBy then ordering. IteratorSelectIterator.TryGetFirst and TryGetLast ask the ordered iterator for its one element (a scan with the caching comparer)
// and run the selectors on it only; Contains and Count enumerate the sorted sequence and run the selectors on every element; GroupByIterator has no cheap count, so Any scans the ordering. The differential run compares results, exceptions and logs.
internal static partial class Program
{
    [CorpusEntry] static void BatchC22()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] none = { };
        List<int> list = new() { 5, 2, 8, 2 };
        Outcome("c22-ord-select-first", () => Show(a.OrderBy(x => T("k", x % 4)).Select(x => T("s", x * 2)).First())); Value("c22-ord-select-first-log", TakeLog());
        Outcome("c22-ord-select-last", () => Show(a.OrderBy(x => T("k", x % 4)).Select(x => T("s", x * 2)).Last())); Value("c22-ord-select-last-log", TakeLog());
        Outcome("c22-ord-select-first-empty", () => Show(none.OrderBy(x => T("k", x)).Select(x => T("s", x)).First())); Value("c22-ord-select-first-empty-log", TakeLog());
        Outcome("c22-ord-select-firstordefault-empty", () => Show(none.OrderBy(x => T("k", x)).Select(x => T("s", x + 1)).FirstOrDefault())); Value("c22-ord-select-firstordefault-empty-log", TakeLog());
        Outcome("c22-ord-select-lastordefault", () => Show(a.OrderByDescending(x => T("k", x % 5)).Select(x => T("s", x + 1)).LastOrDefault())); Value("c22-ord-select-lastordefault-log", TakeLog());
        Outcome("c22-ord-thenby-select-first", () => Show(a.OrderBy(x => T("k", x % 2)).ThenByDescending(x => T("t", x)).Select(x => T("s", x - 1)).First())); Value("c22-ord-thenby-select-first-log", TakeLog());
        Outcome("c22-ord-select-select-last", () => Show(a.OrderBy(x => T("k", x % 3)).Select(x => T("s1", x * 3)).Select(y => T("s2", y + 1)).Last())); Value("c22-ord-select-select-last-log", TakeLog());
        Outcome("c22-list-ord-select-first", () => Show(list.OrderBy(x => T("k", x)).Select(x => T("s", x * 10)).First())); Value("c22-list-ord-select-first-log", TakeLog());
        Outcome("c22-where-ord-select-first", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k", x)).Select(x => T("s", x * 5)).First())); Value("c22-where-ord-select-first-log", TakeLog());
        Outcome("c22-ord-select-contains", () => Show(a.OrderBy(x => T("k", x % 4)).Select(x => T("s", x * 2)).Contains(6))); Value("c22-ord-select-contains-log", TakeLog());
        Outcome("c22-ord-select-contains-miss", () => Show(a.OrderBy(x => T("k", x % 4)).Select(x => T("s", x * 2)).Contains(7))); Value("c22-ord-select-contains-miss-log", TakeLog());
        Outcome("c22-ord-where-select-contains", () => Show(a.OrderBy(x => T("k", x)).Where(x => T("w", x) > 1).Select(x => T("s", x + 1)).Contains(5))); Value("c22-ord-where-select-contains-log", TakeLog());
        Outcome("c22-ord-select-count", () => Show(a.OrderBy(x => T("k", x % 4)).Select(x => T("s", x * 2)).Count())); Value("c22-ord-select-count-log", TakeLog());
        Outcome("c22-ord-where-select-count", () => Show(a.OrderBy(x => T("k", x)).Where(x => T("w", x) > 1).Select(x => T("s", x * 2)).Count())); Value("c22-ord-where-select-count-log", TakeLog());
        Outcome("c22-gb-orderby-any", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).Any())); Value("c22-gb-orderby-any-log", TakeLog());
        Outcome("c22-gb-orderby-any-empty", () => Show(none.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).Any())); Value("c22-gb-orderby-any-empty-log", TakeLog());
        Outcome("c22-gb-element-orderbydesc-any", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).OrderByDescending(g => T("ok", g.Key)).Any())); Value("c22-gb-element-orderbydesc-any-log", TakeLog());
        Outcome("c22-gb-orderby-select-last", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).Select(g => T("s", g.Count())).Last())); Value("c22-gb-orderby-select-last-log", TakeLog());
        Outcome("c22-gb-orderby-select-count", () => Show(a.GroupBy(x => T("k", x % 3)).OrderBy(g => T("ok", g.Key)).Select(g => T("s", g.Key)).Count())); Value("c22-gb-orderby-select-count-log", TakeLog());
        Outcome("c22-gb-orderby-first-sum", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 2)).OrderBy(g => T("ok", -g.Key)).First().Sum())); Value("c22-gb-orderby-first-sum-log", TakeLog());
        Outcome("c22-q-group-into-orderby-first", () => Show((from x in a group x by T("k", x % 3) into g orderby g.Key descending select g.Key).First())); Value("c22-q-group-into-orderby-first-log", TakeLog());
        Outcome("c22-q-group-into-orderby-count", () => Show((from x in a group x by T("k", x % 4) into g orderby g.Count() select g.Key).Count())); Value("c22-q-group-into-orderby-count-log", TakeLog());
    }
}
