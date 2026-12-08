#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C20 (stream C): Take(n).ElementAt(k) with k < n behind a GroupBy or join head (IEnumerableSkipTakeIterator.TryGetElementAt asks the iterator in front for the element at the index, so the Take is not part of the query), and
// Enumerable.Range, Repeat and Empty as the inner operand of a join. The differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC20()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        Outcome("c20-gb-take-elementat", () => Show(a.GroupBy(x => T("k", x % 3)).Take(2).ElementAt(1).Key)); Value("c20-gb-take-elementat-log", TakeLog());
        Outcome("c20-gb-take-elementat0", () => Show(a.GroupBy(x => T("k", x % 3)).Take(2).ElementAt(0).Key)); Value("c20-gb-take-elementat0-log", TakeLog());
        Outcome("c20-gb-take-elementatordefault", () => Show(a.GroupBy(x => T("k", x % 3)).Take(3).ElementAtOrDefault(2)!.Key)); Value("c20-gb-take-elementatordefault-log", TakeLog());
        Outcome("c20-gb-result-take-elementat", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 10 + g.Count())).Take(3).ElementAt(1))); Value("c20-gb-result-take-elementat-log", TakeLog());
        Outcome("c20-gb-where-take-elementat", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) > 0).Take(2).ElementAt(1).Key)); Value("c20-gb-where-take-elementat-log", TakeLog());
        Outcome("c20-gb-take-elementat-select", () => Show(a.GroupBy(x => T("k", x % 3)).Take(3).Select(g => T("s", g.Key)).ElementAt(1))); Value("c20-gb-take-elementat-select-log", TakeLog());
        Outcome("c20-join-take-elementat", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Take(5).ElementAt(2))); Value("c20-join-take-elementat-log", TakeLog());
        Outcome("c20-join-take-elementatordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Take(5).ElementAtOrDefault(3))); Value("c20-join-take-elementatordefault-log", TakeLog());
        Outcome("c20-groupjoin-take-elementat", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Take(4).ElementAt(2))); Value("c20-groupjoin-take-elementat-log", TakeLog());
        Outcome("c20-join-range-inner", () => Show(a.Join(Enumerable.Range(1, 5), x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).ToArray())); Value("c20-join-range-inner-log", TakeLog());
        Outcome("c20-join-empty-inner", () => Show(a.Join(Enumerable.Empty<int>(), x => T("ok", x), y => T("ik", y), (x, y) => x + y).ToArray())); Value("c20-join-empty-inner-log", TakeLog());
        Outcome("c20-join-repeat-inner", () => Show(a.Join(Enumerable.Repeat(4, 3), x => T("ok", x), y => T("ik", y), (x, y) => x + y).ToArray())); Value("c20-join-repeat-inner-log", TakeLog());
        Outcome("c20-groupjoin-range-inner", () => Show(a.GroupJoin(Enumerable.Range(1, 5), x => x, y => y, (x, ys) => x * 10 + ys.Count()).ToArray())); Value("c20-groupjoin-range-inner-log", TakeLog());
        Outcome("c20-leftjoin-range-inner", () => Show(a.LeftJoin(Enumerable.Range(3, 3), x => x, y => y, (x, y) => x * 10 + y).ToArray())); Value("c20-leftjoin-range-inner-log", TakeLog());
        Outcome("c20-join-range-inner-count", () => Show(a.Join(Enumerable.Range(1, 5), x => x, y => y, (x, y) => x + y).Count())); Value("c20-join-range-inner-count-log", TakeLog());
        Outcome("c20-groupby-comparer-range", () => Show(Enumerable.Range(1, 6).GroupBy(x => x % 3).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c20-groupby-comparer-range-log", TakeLog());
    }
}
