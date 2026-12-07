#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head distinct): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_distinct()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("distinct-count", () => Show(a.Distinct().Count())); Value("distinct-count-log", TakeLog());
        Outcome("distinct-count-pred", () => Show(a.Distinct().Count(v => T("p", v) > 2))); Value("distinct-count-pred-log", TakeLog());
        Outcome("distinct-longcount", () => Show(a.Distinct().LongCount())); Value("distinct-longcount-log", TakeLog());
        Outcome("distinct-any", () => Show(a.Distinct().Any())); Value("distinct-any-log", TakeLog());
        Outcome("distinct-any-pred", () => Show(a.Distinct().Any(v => T("p", v) > 3))); Value("distinct-any-pred-log", TakeLog());
        Outcome("distinct-all", () => Show(a.Distinct().All(v => T("p", v) > 0))); Value("distinct-all-log", TakeLog());
        Outcome("distinct-first", () => Show(a.Distinct().First())); Value("distinct-first-log", TakeLog());
        Outcome("distinct-first-pred", () => Show(a.Distinct().First(v => T("p", v) > 3))); Value("distinct-first-pred-log", TakeLog());
        Outcome("distinct-firstordefault", () => Show(a.Distinct().FirstOrDefault())); Value("distinct-firstordefault-log", TakeLog());
        Outcome("distinct-last", () => Show(a.Distinct().Last())); Value("distinct-last-log", TakeLog());
        Outcome("distinct-single-pred", () => Show(a.Distinct().Single(v => T("p", v) > 0))); Value("distinct-single-pred-log", TakeLog());
        Outcome("distinct-elementat", () => Show(a.Distinct().ElementAt(2))); Value("distinct-elementat-log", TakeLog());
        Outcome("distinct-contains", () => Show(a.Distinct().Contains(14))); Value("distinct-contains-log", TakeLog());
        Outcome("distinct-sum", () => Show(a.Distinct().Sum())); Value("distinct-sum-log", TakeLog());
        Outcome("distinct-sum-selector", () => Show(a.Distinct().Sum(v => T("sel", v)))); Value("distinct-sum-selector-log", TakeLog());
        Outcome("distinct-max", () => Show(a.Distinct().Max())); Value("distinct-max-log", TakeLog());
        Outcome("distinct-min-selector", () => Show(a.Distinct().Min(v => T("sel", v)))); Value("distinct-min-selector-log", TakeLog());
        Outcome("distinct-average-selector", () => Show(a.Distinct().Average(v => T("sel", v)))); Value("distinct-average-selector-log", TakeLog());
        Outcome("distinct-aggregate", () => Show(a.Distinct().Aggregate((s, v) => T("ag", s + v)))); Value("distinct-aggregate-log", TakeLog());
        Outcome("distinct-aggregate-seed", () => Show(a.Distinct().Aggregate(0, (s, v) => T("ag", s + v)))); Value("distinct-aggregate-seed-log", TakeLog());
        Outcome("distinct-aggregate-result", () => Show(a.Distinct().Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("distinct-aggregate-result-log", TakeLog());
        Outcome("distinct-tohashset", () => Show(a.Distinct().ToHashSet())); Value("distinct-tohashset-log", TakeLog());
        Outcome("distinct-todictionary", () => Show(a.Distinct().ToDictionary(v => T("dk", v)))); Value("distinct-todictionary-log", TakeLog());
        Outcome("distinct-toarray", () => Show(a.Distinct().ToArray())); Value("distinct-toarray-log", TakeLog());
        Outcome("distinct-tolist", () => Show(a.Distinct().ToList())); Value("distinct-tolist-log", TakeLog());
        Outcome("distinct-longcount-pred", () => Show(a.Distinct().LongCount(v => T("p", v) > 2))); Value("distinct-longcount-pred-log", TakeLog());
        Outcome("distinct-firstordefault-pred", () => Show(a.Distinct().FirstOrDefault(v => T("p", v) > 3))); Value("distinct-firstordefault-pred-log", TakeLog());
        Outcome("distinct-firstordefault-default", () => Show(a.Distinct().FirstOrDefault(-1))); Value("distinct-firstordefault-default-log", TakeLog());
        Outcome("distinct-firstordefault-pred-default", () => Show(a.Distinct().FirstOrDefault(v => T("p", v) > 100, -1))); Value("distinct-firstordefault-pred-default-log", TakeLog());
        Outcome("distinct-last-pred", () => Show(a.Distinct().Last(v => T("p", v) > 3))); Value("distinct-last-pred-log", TakeLog());
        Outcome("distinct-lastordefault", () => Show(a.Distinct().LastOrDefault())); Value("distinct-lastordefault-log", TakeLog());
        Outcome("distinct-lastordefault-pred-default", () => Show(a.Distinct().LastOrDefault(v => T("p", v) > 100, -1))); Value("distinct-lastordefault-pred-default-log", TakeLog());
        Outcome("distinct-single", () => Show(a.Distinct().Single())); Value("distinct-single-log", TakeLog());
        Outcome("distinct-singleordefault", () => Show(a.Distinct().SingleOrDefault())); Value("distinct-singleordefault-log", TakeLog());
        Outcome("distinct-singleordefault-pred", () => Show(a.Distinct().SingleOrDefault(v => T("p", v) == 14))); Value("distinct-singleordefault-pred-log", TakeLog());
        Outcome("distinct-singleordefault-default", () => Show(a.Distinct().SingleOrDefault(-1))); Value("distinct-singleordefault-default-log", TakeLog());
        Outcome("distinct-singleordefault-pred-default", () => Show(a.Distinct().SingleOrDefault(v => T("p", v) > 100, -1))); Value("distinct-singleordefault-pred-default-log", TakeLog());
        Outcome("distinct-elementatordefault", () => Show(a.Distinct().ElementAtOrDefault(20))); Value("distinct-elementatordefault-log", TakeLog());
        Outcome("distinct-max-selector", () => Show(a.Distinct().Max(v => T("sel", v)))); Value("distinct-max-selector-log", TakeLog());
        Outcome("distinct-min", () => Show(a.Distinct().Min())); Value("distinct-min-log", TakeLog());
        Outcome("distinct-average", () => Show(a.Distinct().Average())); Value("distinct-average-log", TakeLog());
        Outcome("distinct-minby", () => Show(a.Distinct().MinBy(v => T("mk", v % 3)))); Value("distinct-minby-log", TakeLog());
        Outcome("distinct-maxby", () => Show(a.Distinct().MaxBy(v => T("mk", v % 3)))); Value("distinct-maxby-log", TakeLog());
        Outcome("distinct-todictionary-element", () => Show(a.Distinct().ToDictionary(v => T("dk", v), v => T("de", v)))); Value("distinct-todictionary-element-log", TakeLog());
        Outcome("distinct-tohashset-comparer", () => Show(a.Distinct().ToHashSet(tc))); Value("distinct-tohashset-comparer-log", TakeLog());
        Outcome("distinct-tohashset-comparer-default", () => Show(a.Distinct().ToHashSet(EqualityComparer<int>.Default))); Value("distinct-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("distinct-contains-comparer", () => Show(a.Distinct().Contains(14, tc))); Value("distinct-contains-comparer-log", TakeLog());
        Outcome("distinct-contains-comparer-default", () => Show(a.Distinct().Contains(14, EqualityComparer<int>.Default))); Value("distinct-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("distinct-sequenceequal", () => Show(a.Distinct().SequenceEqual(new[] { 4, 1, 3 }))); Value("distinct-sequenceequal-log", TakeLog()); // fallback
    }
}
