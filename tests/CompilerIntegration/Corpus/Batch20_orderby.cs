#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head orderby): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_orderby()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("orderby-count", () => Show(a.OrderBy(x => T("ok", x)).Count())); Value("orderby-count-log", TakeLog());
        Outcome("orderby-count-pred", () => Show(a.OrderBy(x => T("ok", x)).Count(v => T("p", v) > 2))); Value("orderby-count-pred-log", TakeLog());
        Outcome("orderby-longcount", () => Show(a.OrderBy(x => T("ok", x)).LongCount())); Value("orderby-longcount-log", TakeLog()); // fallback
        Outcome("orderby-any", () => Show(a.OrderBy(x => T("ok", x)).Any())); Value("orderby-any-log", TakeLog());
        Outcome("orderby-any-pred", () => Show(a.OrderBy(x => T("ok", x)).Any(v => T("p", v) > 3))); Value("orderby-any-pred-log", TakeLog());
        Outcome("orderby-all", () => Show(a.OrderBy(x => T("ok", x)).All(v => T("p", v) > 0))); Value("orderby-all-log", TakeLog());
        Outcome("orderby-first", () => Show(a.OrderBy(x => T("ok", x)).First())); Value("orderby-first-log", TakeLog());
        Outcome("orderby-first-pred", () => Show(a.OrderBy(x => T("ok", x)).First(v => T("p", v) > 3))); Value("orderby-first-pred-log", TakeLog());
        Outcome("orderby-firstordefault", () => Show(a.OrderBy(x => T("ok", x)).FirstOrDefault())); Value("orderby-firstordefault-log", TakeLog());
        Outcome("orderby-last", () => Show(a.OrderBy(x => T("ok", x)).Last())); Value("orderby-last-log", TakeLog());
        Outcome("orderby-single-pred", () => Show(a.OrderBy(x => T("ok", x)).Single(v => T("p", v) > 0))); Value("orderby-single-pred-log", TakeLog());
        Outcome("orderby-elementat", () => Show(a.OrderBy(x => T("ok", x)).ElementAt(2))); Value("orderby-elementat-log", TakeLog()); // fallback
        Outcome("orderby-contains", () => Show(a.OrderBy(x => T("ok", x)).Contains(14))); Value("orderby-contains-log", TakeLog()); // fallback
        Outcome("orderby-sum", () => Show(a.OrderBy(x => T("ok", x)).Sum())); Value("orderby-sum-log", TakeLog());
        Outcome("orderby-sum-selector", () => Show(a.OrderBy(x => T("ok", x)).Sum(v => T("sel", v)))); Value("orderby-sum-selector-log", TakeLog());
        Outcome("orderby-max", () => Show(a.OrderBy(x => T("ok", x)).Max())); Value("orderby-max-log", TakeLog());
        Outcome("orderby-min-selector", () => Show(a.OrderBy(x => T("ok", x)).Min(v => T("sel", v)))); Value("orderby-min-selector-log", TakeLog());
        Outcome("orderby-average-selector", () => Show(a.OrderBy(x => T("ok", x)).Average(v => T("sel", v)))); Value("orderby-average-selector-log", TakeLog());
        Outcome("orderby-aggregate", () => Show(a.OrderBy(x => T("ok", x)).Aggregate((s, v) => T("ag", s + v)))); Value("orderby-aggregate-log", TakeLog());
        Outcome("orderby-aggregate-seed", () => Show(a.OrderBy(x => T("ok", x)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("orderby-aggregate-seed-log", TakeLog());
        Outcome("orderby-aggregate-result", () => Show(a.OrderBy(x => T("ok", x)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("orderby-aggregate-result-log", TakeLog());
        Outcome("orderby-tohashset", () => Show(a.OrderBy(x => T("ok", x)).ToHashSet())); Value("orderby-tohashset-log", TakeLog());
        Outcome("orderby-todictionary", () => Show(a.OrderBy(x => T("ok", x)).ToDictionary(v => T("dk", v)))); Value("orderby-todictionary-log", TakeLog()); // fallback
        Outcome("orderby-toarray", () => Show(a.OrderBy(x => T("ok", x)).ToArray())); Value("orderby-toarray-log", TakeLog());
        Outcome("orderby-tolist", () => Show(a.OrderBy(x => T("ok", x)).ToList())); Value("orderby-tolist-log", TakeLog());
        Outcome("orderby-longcount-pred", () => Show(a.OrderBy(x => T("ok", x)).LongCount(v => T("p", v) > 2))); Value("orderby-longcount-pred-log", TakeLog());
        Outcome("orderby-firstordefault-pred", () => Show(a.OrderBy(x => T("ok", x)).FirstOrDefault(v => T("p", v) > 3))); Value("orderby-firstordefault-pred-log", TakeLog());
        Outcome("orderby-firstordefault-default", () => Show(a.OrderBy(x => T("ok", x)).FirstOrDefault(-1))); Value("orderby-firstordefault-default-log", TakeLog()); // fallback
        Outcome("orderby-firstordefault-pred-default", () => Show(a.OrderBy(x => T("ok", x)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("orderby-firstordefault-pred-default-log", TakeLog()); // fallback
        Outcome("orderby-last-pred", () => Show(a.OrderBy(x => T("ok", x)).Last(v => T("p", v) > 3))); Value("orderby-last-pred-log", TakeLog()); // fallback
        Outcome("orderby-lastordefault", () => Show(a.OrderBy(x => T("ok", x)).LastOrDefault())); Value("orderby-lastordefault-log", TakeLog());
        Outcome("orderby-lastordefault-pred-default", () => Show(a.OrderBy(x => T("ok", x)).LastOrDefault(v => T("p", v) > 100, -1))); Value("orderby-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("orderby-single", () => Show(a.OrderBy(x => T("ok", x)).Single())); Value("orderby-single-log", TakeLog()); // fallback
        Outcome("orderby-singleordefault", () => Show(a.OrderBy(x => T("ok", x)).SingleOrDefault())); Value("orderby-singleordefault-log", TakeLog()); // fallback
        Outcome("orderby-singleordefault-pred", () => Show(a.OrderBy(x => T("ok", x)).SingleOrDefault(v => T("p", v) == 14))); Value("orderby-singleordefault-pred-log", TakeLog());
        Outcome("orderby-singleordefault-default", () => Show(a.OrderBy(x => T("ok", x)).SingleOrDefault(-1))); Value("orderby-singleordefault-default-log", TakeLog()); // fallback
        Outcome("orderby-singleordefault-pred-default", () => Show(a.OrderBy(x => T("ok", x)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("orderby-singleordefault-pred-default-log", TakeLog()); // fallback
        Outcome("orderby-elementatordefault", () => Show(a.OrderBy(x => T("ok", x)).ElementAtOrDefault(20))); Value("orderby-elementatordefault-log", TakeLog()); // fallback
        Outcome("orderby-max-selector", () => Show(a.OrderBy(x => T("ok", x)).Max(v => T("sel", v)))); Value("orderby-max-selector-log", TakeLog());
        Outcome("orderby-min", () => Show(a.OrderBy(x => T("ok", x)).Min())); Value("orderby-min-log", TakeLog());
        Outcome("orderby-average", () => Show(a.OrderBy(x => T("ok", x)).Average())); Value("orderby-average-log", TakeLog());
        Outcome("orderby-minby", () => Show(a.OrderBy(x => T("ok", x)).MinBy(v => T("mk", v % 3)))); Value("orderby-minby-log", TakeLog()); // fallback
        Outcome("orderby-maxby", () => Show(a.OrderBy(x => T("ok", x)).MaxBy(v => T("mk", v % 3)))); Value("orderby-maxby-log", TakeLog()); // fallback
        Outcome("orderby-todictionary-element", () => Show(a.OrderBy(x => T("ok", x)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("orderby-todictionary-element-log", TakeLog()); // fallback
        Outcome("orderby-tohashset-comparer", () => Show(a.OrderBy(x => T("ok", x)).ToHashSet(tc))); Value("orderby-tohashset-comparer-log", TakeLog());
        Outcome("orderby-tohashset-comparer-default", () => Show(a.OrderBy(x => T("ok", x)).ToHashSet(EqualityComparer<int>.Default))); Value("orderby-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("orderby-contains-comparer", () => Show(a.OrderBy(x => T("ok", x)).Contains(14, tc))); Value("orderby-contains-comparer-log", TakeLog()); // fallback
        Outcome("orderby-contains-comparer-default", () => Show(a.OrderBy(x => T("ok", x)).Contains(14, EqualityComparer<int>.Default))); Value("orderby-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("orderby-sequenceequal", () => Show(a.OrderBy(x => T("ok", x)).SequenceEqual(new[] { 4, 1, 3 }))); Value("orderby-sequenceequal-log", TakeLog()); // fallback
    }
}
