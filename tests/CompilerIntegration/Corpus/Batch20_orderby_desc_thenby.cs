#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head orderby-desc-thenby): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_orderby_desc_thenby()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("orderby-desc-thenby-count", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Count())); Value("orderby-desc-thenby-count-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-count-pred", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Count(v => T("p", v) > 2))); Value("orderby-desc-thenby-count-pred-log", TakeLog());
        Outcome("orderby-desc-thenby-longcount", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).LongCount())); Value("orderby-desc-thenby-longcount-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-any", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Any())); Value("orderby-desc-thenby-any-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-any-pred", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Any(v => T("p", v) > 3))); Value("orderby-desc-thenby-any-pred-log", TakeLog());
        Outcome("orderby-desc-thenby-all", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).All(v => T("p", v) > 0))); Value("orderby-desc-thenby-all-log", TakeLog());
        Outcome("orderby-desc-thenby-first", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).First())); Value("orderby-desc-thenby-first-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-first-pred", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).First(v => T("p", v) > 3))); Value("orderby-desc-thenby-first-pred-log", TakeLog());
        Outcome("orderby-desc-thenby-firstordefault", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).FirstOrDefault())); Value("orderby-desc-thenby-firstordefault-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-last", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Last())); Value("orderby-desc-thenby-last-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-single-pred", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Single(v => T("p", v) > 0))); Value("orderby-desc-thenby-single-pred-log", TakeLog());
        Outcome("orderby-desc-thenby-elementat", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).ElementAt(2))); Value("orderby-desc-thenby-elementat-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-contains", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Contains(14))); Value("orderby-desc-thenby-contains-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-sum", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Sum())); Value("orderby-desc-thenby-sum-log", TakeLog());
        Outcome("orderby-desc-thenby-sum-selector", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Sum(v => T("sel", v)))); Value("orderby-desc-thenby-sum-selector-log", TakeLog());
        Outcome("orderby-desc-thenby-max", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Max())); Value("orderby-desc-thenby-max-log", TakeLog());
        Outcome("orderby-desc-thenby-min-selector", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Min(v => T("sel", v)))); Value("orderby-desc-thenby-min-selector-log", TakeLog());
        Outcome("orderby-desc-thenby-average-selector", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Average(v => T("sel", v)))); Value("orderby-desc-thenby-average-selector-log", TakeLog());
        Outcome("orderby-desc-thenby-aggregate", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Aggregate((s, v) => T("ag", s + v)))); Value("orderby-desc-thenby-aggregate-log", TakeLog());
        Outcome("orderby-desc-thenby-aggregate-seed", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("orderby-desc-thenby-aggregate-seed-log", TakeLog());
        Outcome("orderby-desc-thenby-aggregate-result", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("orderby-desc-thenby-aggregate-result-log", TakeLog());
        Outcome("orderby-desc-thenby-tohashset", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).ToHashSet())); Value("orderby-desc-thenby-tohashset-log", TakeLog());
        Outcome("orderby-desc-thenby-todictionary", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).ToDictionary(v => T("dk", v)))); Value("orderby-desc-thenby-todictionary-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-toarray", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).ToArray())); Value("orderby-desc-thenby-toarray-log", TakeLog());
        Outcome("orderby-desc-thenby-tolist", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).ToList())); Value("orderby-desc-thenby-tolist-log", TakeLog());
        Outcome("orderby-desc-thenby-longcount-pred", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).LongCount(v => T("p", v) > 2))); Value("orderby-desc-thenby-longcount-pred-log", TakeLog());
        Outcome("orderby-desc-thenby-firstordefault-pred", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).FirstOrDefault(v => T("p", v) > 3))); Value("orderby-desc-thenby-firstordefault-pred-log", TakeLog());
        Outcome("orderby-desc-thenby-firstordefault-default", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).FirstOrDefault(-1))); Value("orderby-desc-thenby-firstordefault-default-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-firstordefault-pred-default", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("orderby-desc-thenby-firstordefault-pred-default-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-last-pred", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Last(v => T("p", v) > 3))); Value("orderby-desc-thenby-last-pred-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-lastordefault", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).LastOrDefault())); Value("orderby-desc-thenby-lastordefault-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-lastordefault-pred-default", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).LastOrDefault(v => T("p", v) > 100, -1))); Value("orderby-desc-thenby-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-single", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Single())); Value("orderby-desc-thenby-single-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-singleordefault", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).SingleOrDefault())); Value("orderby-desc-thenby-singleordefault-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-singleordefault-pred", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).SingleOrDefault(v => T("p", v) == 14))); Value("orderby-desc-thenby-singleordefault-pred-log", TakeLog());
        Outcome("orderby-desc-thenby-singleordefault-default", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).SingleOrDefault(-1))); Value("orderby-desc-thenby-singleordefault-default-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-singleordefault-pred-default", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("orderby-desc-thenby-singleordefault-pred-default-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-elementatordefault", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).ElementAtOrDefault(20))); Value("orderby-desc-thenby-elementatordefault-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-max-selector", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Max(v => T("sel", v)))); Value("orderby-desc-thenby-max-selector-log", TakeLog());
        Outcome("orderby-desc-thenby-min", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Min())); Value("orderby-desc-thenby-min-log", TakeLog());
        Outcome("orderby-desc-thenby-average", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Average())); Value("orderby-desc-thenby-average-log", TakeLog());
        Outcome("orderby-desc-thenby-minby", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).MinBy(v => T("mk", v % 3)))); Value("orderby-desc-thenby-minby-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-maxby", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).MaxBy(v => T("mk", v % 3)))); Value("orderby-desc-thenby-maxby-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-todictionary-element", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("orderby-desc-thenby-todictionary-element-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-tohashset-comparer", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).ToHashSet(tc))); Value("orderby-desc-thenby-tohashset-comparer-log", TakeLog());
        Outcome("orderby-desc-thenby-tohashset-comparer-default", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).ToHashSet(EqualityComparer<int>.Default))); Value("orderby-desc-thenby-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-contains-comparer", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Contains(14, tc))); Value("orderby-desc-thenby-contains-comparer-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-contains-comparer-default", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).Contains(14, EqualityComparer<int>.Default))); Value("orderby-desc-thenby-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("orderby-desc-thenby-sequenceequal", () => Show(a.OrderByDescending(x => T("ok", x % 3)).ThenBy(x => T("tk", x)).SequenceEqual(new[] { 4, 1, 3 }))); Value("orderby-desc-thenby-sequenceequal-log", TakeLog()); // fallback
    }
}
