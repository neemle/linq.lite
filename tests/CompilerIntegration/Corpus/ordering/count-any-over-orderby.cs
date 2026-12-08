#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C5 (stream C): Count and Any over OrderBy and ThenBy (OrderedIterator.GetCount asks the iterator in front, no key selector runs; Any scans with TryGetFirst when a Where hides the count), and Last with a predicate over Order and OrderDescending
// (OrderedIterator.TryGetLast(predicate)). Every row prints the result (or the exception) and the log of every traced lambda; the differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC5()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        var la = new List<int>(a);
        string?[] words = { "b", "B", null, "a", "bb", "a", null };
        Outcome("c5-ob-tb-count", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Count())); Value("c5-ob-tb-count-log", TakeLog());
        Outcome("c5-ob-count", () => Show(a.OrderBy(x => T("k1", x % 3)).Count())); Value("c5-ob-count-log", TakeLog());
        Outcome("c5-ob-tb-count-list", () => Show(la.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Count())); Value("c5-ob-tb-count-list-log", TakeLog());
        Outcome("c5-where-ob-tb-count", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Count())); Value("c5-where-ob-tb-count-log", TakeLog());
        Outcome("c5-select-ob-tb-count", () => Show(a.Select(x => T("s", x * 2)).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Count())); Value("c5-select-ob-tb-count-log", TakeLog());
        Outcome("c5-list-select-ob-count", () => Show(la.Select(x => T("s", x * 2)).OrderByDescending(x => T("k1", x % 3)).Count())); Value("c5-list-select-ob-count-log", TakeLog());
        Outcome("c5-traced-ob-tb-count", () => Show(new TracedSource<int>("src", 3, 1, 2).OrderBy(x => T("k1", x)).ThenBy(x => T("k2", x)).Count())); Value("c5-traced-ob-tb-count-log", TakeLog());
        Outcome("c5-ob-tb-longcount", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).LongCount())); Value("c5-ob-tb-longcount-log", TakeLog());
        Outcome("c5-ob-tb-any", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Any())); Value("c5-ob-tb-any-log", TakeLog());
        Outcome("c5-select-ob-tb-any", () => Show(a.Select(x => T("s", x * 2)).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Any())); Value("c5-select-ob-tb-any-log", TakeLog());
        Outcome("c5-list-ob-tb-any", () => Show(la.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Any())); Value("c5-list-ob-tb-any-log", TakeLog());
        Outcome("c5-where-ob-tb-any", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Any())); Value("c5-where-ob-tb-any-log", TakeLog());
        Outcome("c5-where-ob-any", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).Any())); Value("c5-where-ob-any-log", TakeLog());
        Outcome("c5-where-ob-any-none", () => Show(a.Where(x => T("w", x) > 100).OrderBy(x => T("k1", x % 3)).Any())); Value("c5-where-ob-any-none-log", TakeLog());
        Outcome("c5-list-where-select-ob-any", () => Show(la.Where(x => T("w", x) > 1).Select(x => T("s", x * 2)).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Any())); Value("c5-list-where-select-ob-any-log", TakeLog());
        Outcome("c5-order-last-pred", () => Show(a.Order().Last(v => T("p", v) > 3))); Value("c5-order-last-pred-log", TakeLog());
        Outcome("c5-order-last-pred-none", () => Show(a.Order().Last(v => T("p", v) > 100))); Value("c5-order-last-pred-none-log", TakeLog());
        Outcome("c5-orderdesc-last-pred", () => Show(a.OrderDescending().Last(v => T("p", v) > 3))); Value("c5-orderdesc-last-pred-log", TakeLog());
        Outcome("c5-order-lastordefault-pred-default", () => Show(a.Order().LastOrDefault(v => T("p", v) > 100, -1))); Value("c5-order-lastordefault-pred-default-log", TakeLog());
        Outcome("c5-where-order-last-pred", () => Show(a.Where(x => T("w", x) > 1).Order().Last(v => T("p", v) > 3))); Value("c5-where-order-last-pred-log", TakeLog());
        Outcome("c5-select-order-lastordefault-pred", () => Show(a.Select(x => T("s", x * 2)).Order().LastOrDefault(v => T("p", v) > 3))); Value("c5-select-order-lastordefault-pred-log", TakeLog());
        Outcome("c5-words-order-last-pred", () => Show(words.Where(x => x != null).Order().Last(v => v!.Length > 0))); Value("c5-words-order-last-pred-log", TakeLog());
        Outcome("c5-ow-first", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).First())); Value("c5-ow-first-log", TakeLog());
        Outcome("c5-ow-firstordefault", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).FirstOrDefault())); Value("c5-ow-firstordefault-log", TakeLog());
        Outcome("c5-ow-firstordefault-default", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).FirstOrDefault(-1))); Value("c5-ow-firstordefault-default-log", TakeLog());
        Outcome("c5-ow-last", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Last())); Value("c5-ow-last-log", TakeLog());
        Outcome("c5-ow-lastordefault", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).LastOrDefault())); Value("c5-ow-lastordefault-log", TakeLog());
        Outcome("c5-ow-last-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Last(v => T("p", v) > 3))); Value("c5-ow-last-pred-log", TakeLog());
        Outcome("c5-ow-lastordefault-pred-default", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).LastOrDefault(v => T("p", v) > 100, -1))); Value("c5-ow-lastordefault-pred-default-log", TakeLog());
        Outcome("c5-ow-elementat", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ElementAt(2))); Value("c5-ow-elementat-log", TakeLog());
        Outcome("c5-ow-elementat-first", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ElementAt(0))); Value("c5-ow-elementat-first-log", TakeLog());
        Outcome("c5-ow-elementatordefault", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ElementAtOrDefault(20))); Value("c5-ow-elementatordefault-log", TakeLog());
        Outcome("c5-ow-elementat-throws", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ElementAt(20))); Value("c5-ow-elementat-throws-log", TakeLog());
        Outcome("c5-ow-contains", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Contains(14))); Value("c5-ow-contains-log", TakeLog());
        Outcome("c5-ow-contains-missing", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Contains(99))); Value("c5-ow-contains-missing-log", TakeLog());
        Outcome("c5-ow-first-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).First(v => T("p", v) > 3))); Value("c5-ow-first-pred-log", TakeLog());
        Outcome("c5-ow2-last", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Where(v => T("w2", v) < 10).Last())); Value("c5-ow2-last-log", TakeLog());
        Outcome("c5-ow-tb-last", () => Show(a.OrderBy(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Where(v => T("w", v) > 1).Last())); Value("c5-ow-tb-last-log", TakeLog());
        Outcome("c5-ow-tb-elementat", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Where(v => T("w", v) > 1).ElementAt(2))); Value("c5-ow-tb-elementat-log", TakeLog());
        Outcome("c5-ow-tb-first", () => Show(a.OrderBy(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Where(v => T("w", v) > 1).First())); Value("c5-ow-tb-first-log", TakeLog());
        Outcome("c5-ow-list-last", () => Show(la.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Last())); Value("c5-ow-list-last-log", TakeLog());
        Outcome("c5-ow-select-elementat", () => Show(a.Select(x => T("s", x * 2)).OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ElementAt(2))); Value("c5-ow-select-elementat-log", TakeLog());
        Outcome("c5-ow-where-last", () => Show(a.Where(x => T("w0", x) > 0).OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Last())); Value("c5-ow-where-last-log", TakeLog());
        Outcome("c5-ow-none-first", () => Show(a.OrderBy(x => T("ok", x)).Where(v => v > 100).FirstOrDefault(-3))); Value("c5-ow-none-first-log", TakeLog());
        Outcome("c5-ow-none-last", () => Show(a.OrderBy(x => T("ok", x)).Where(v => v > 100).Last())); Value("c5-ow-none-last-log", TakeLog());
        Outcome("c5-ow-traced-last", () => Show(new TracedSource<int>("src", 3, 1, 2).OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Last())); Value("c5-ow-traced-last-log", TakeLog());
        Outcome("c5-ow-traced-first", () => Show(new TracedSource<int>("src", 3, 1, 2).OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).First())); Value("c5-ow-traced-first-log", TakeLog());
        Outcome("c5-ow-null-comparer-contains", () => Show(a.OrderBy(x => x).Where(v => v > 1).Contains(4, null))); Value("c5-ow-null-comparer-contains-log", TakeLog());
    }
}
