#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head distinct-list): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_distinct_list()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("distinct-list-count", () => Show(la.Distinct().Count())); Value("distinct-list-count-log", TakeLog());
        Outcome("distinct-list-count-pred", () => Show(la.Distinct().Count(v => T("p", v) > 2))); Value("distinct-list-count-pred-log", TakeLog());
        Outcome("distinct-list-longcount", () => Show(la.Distinct().LongCount())); Value("distinct-list-longcount-log", TakeLog());
        Outcome("distinct-list-any", () => Show(la.Distinct().Any())); Value("distinct-list-any-log", TakeLog());
        Outcome("distinct-list-any-pred", () => Show(la.Distinct().Any(v => T("p", v) > 3))); Value("distinct-list-any-pred-log", TakeLog());
        Outcome("distinct-list-all", () => Show(la.Distinct().All(v => T("p", v) > 0))); Value("distinct-list-all-log", TakeLog());
        Outcome("distinct-list-first", () => Show(la.Distinct().First())); Value("distinct-list-first-log", TakeLog());
        Outcome("distinct-list-first-pred", () => Show(la.Distinct().First(v => T("p", v) > 3))); Value("distinct-list-first-pred-log", TakeLog());
        Outcome("distinct-list-firstordefault", () => Show(la.Distinct().FirstOrDefault())); Value("distinct-list-firstordefault-log", TakeLog());
        Outcome("distinct-list-last", () => Show(la.Distinct().Last())); Value("distinct-list-last-log", TakeLog());
        Outcome("distinct-list-single-pred", () => Show(la.Distinct().Single(v => T("p", v) > 0))); Value("distinct-list-single-pred-log", TakeLog());
        Outcome("distinct-list-elementat", () => Show(la.Distinct().ElementAt(2))); Value("distinct-list-elementat-log", TakeLog());
        Outcome("distinct-list-contains", () => Show(la.Distinct().Contains(14))); Value("distinct-list-contains-log", TakeLog());
        Outcome("distinct-list-sum", () => Show(la.Distinct().Sum())); Value("distinct-list-sum-log", TakeLog());
        Outcome("distinct-list-sum-selector", () => Show(la.Distinct().Sum(v => T("sel", v)))); Value("distinct-list-sum-selector-log", TakeLog());
        Outcome("distinct-list-max", () => Show(la.Distinct().Max())); Value("distinct-list-max-log", TakeLog());
        Outcome("distinct-list-min-selector", () => Show(la.Distinct().Min(v => T("sel", v)))); Value("distinct-list-min-selector-log", TakeLog());
        Outcome("distinct-list-average-selector", () => Show(la.Distinct().Average(v => T("sel", v)))); Value("distinct-list-average-selector-log", TakeLog());
        Outcome("distinct-list-aggregate", () => Show(la.Distinct().Aggregate((s, v) => T("ag", s + v)))); Value("distinct-list-aggregate-log", TakeLog());
        Outcome("distinct-list-aggregate-seed", () => Show(la.Distinct().Aggregate(0, (s, v) => T("ag", s + v)))); Value("distinct-list-aggregate-seed-log", TakeLog());
        Outcome("distinct-list-aggregate-result", () => Show(la.Distinct().Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("distinct-list-aggregate-result-log", TakeLog());
        Outcome("distinct-list-tohashset", () => Show(la.Distinct().ToHashSet())); Value("distinct-list-tohashset-log", TakeLog());
        Outcome("distinct-list-todictionary", () => Show(la.Distinct().ToDictionary(v => T("dk", v)))); Value("distinct-list-todictionary-log", TakeLog());
        Outcome("distinct-list-toarray", () => Show(la.Distinct().ToArray())); Value("distinct-list-toarray-log", TakeLog());
        Outcome("distinct-list-tolist", () => Show(la.Distinct().ToList())); Value("distinct-list-tolist-log", TakeLog());
        Outcome("distinct-list-longcount-pred", () => Show(la.Distinct().LongCount(v => T("p", v) > 2))); Value("distinct-list-longcount-pred-log", TakeLog());
        Outcome("distinct-list-firstordefault-pred", () => Show(la.Distinct().FirstOrDefault(v => T("p", v) > 3))); Value("distinct-list-firstordefault-pred-log", TakeLog());
        Outcome("distinct-list-firstordefault-default", () => Show(la.Distinct().FirstOrDefault(-1))); Value("distinct-list-firstordefault-default-log", TakeLog());
        Outcome("distinct-list-firstordefault-pred-default", () => Show(la.Distinct().FirstOrDefault(v => T("p", v) > 100, -1))); Value("distinct-list-firstordefault-pred-default-log", TakeLog());
        Outcome("distinct-list-last-pred", () => Show(la.Distinct().Last(v => T("p", v) > 3))); Value("distinct-list-last-pred-log", TakeLog());
        Outcome("distinct-list-lastordefault", () => Show(la.Distinct().LastOrDefault())); Value("distinct-list-lastordefault-log", TakeLog());
        Outcome("distinct-list-lastordefault-pred-default", () => Show(la.Distinct().LastOrDefault(v => T("p", v) > 100, -1))); Value("distinct-list-lastordefault-pred-default-log", TakeLog());
        Outcome("distinct-list-single", () => Show(la.Distinct().Single())); Value("distinct-list-single-log", TakeLog());
        Outcome("distinct-list-singleordefault", () => Show(la.Distinct().SingleOrDefault())); Value("distinct-list-singleordefault-log", TakeLog());
        Outcome("distinct-list-singleordefault-pred", () => Show(la.Distinct().SingleOrDefault(v => T("p", v) == 14))); Value("distinct-list-singleordefault-pred-log", TakeLog());
        Outcome("distinct-list-singleordefault-default", () => Show(la.Distinct().SingleOrDefault(-1))); Value("distinct-list-singleordefault-default-log", TakeLog());
        Outcome("distinct-list-singleordefault-pred-default", () => Show(la.Distinct().SingleOrDefault(v => T("p", v) > 100, -1))); Value("distinct-list-singleordefault-pred-default-log", TakeLog());
        Outcome("distinct-list-elementatordefault", () => Show(la.Distinct().ElementAtOrDefault(20))); Value("distinct-list-elementatordefault-log", TakeLog());
        Outcome("distinct-list-max-selector", () => Show(la.Distinct().Max(v => T("sel", v)))); Value("distinct-list-max-selector-log", TakeLog());
        Outcome("distinct-list-min", () => Show(la.Distinct().Min())); Value("distinct-list-min-log", TakeLog());
        Outcome("distinct-list-average", () => Show(la.Distinct().Average())); Value("distinct-list-average-log", TakeLog());
        Outcome("distinct-list-minby", () => Show(la.Distinct().MinBy(v => T("mk", v % 3)))); Value("distinct-list-minby-log", TakeLog());
        Outcome("distinct-list-maxby", () => Show(la.Distinct().MaxBy(v => T("mk", v % 3)))); Value("distinct-list-maxby-log", TakeLog());
        Outcome("distinct-list-todictionary-element", () => Show(la.Distinct().ToDictionary(v => T("dk", v), v => T("de", v)))); Value("distinct-list-todictionary-element-log", TakeLog());
        Outcome("distinct-list-tohashset-comparer", () => Show(la.Distinct().ToHashSet(tc))); Value("distinct-list-tohashset-comparer-log", TakeLog());
        Outcome("distinct-list-tohashset-comparer-default", () => Show(la.Distinct().ToHashSet(EqualityComparer<int>.Default))); Value("distinct-list-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("distinct-list-contains-comparer", () => Show(la.Distinct().Contains(14, tc))); Value("distinct-list-contains-comparer-log", TakeLog());
        Outcome("distinct-list-contains-comparer-default", () => Show(la.Distinct().Contains(14, EqualityComparer<int>.Default))); Value("distinct-list-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("distinct-list-sequenceequal", () => Show(la.Distinct().SequenceEqual(new[] { 4, 1, 3 }))); Value("distinct-list-sequenceequal-log", TakeLog()); // fallback
    }
}
