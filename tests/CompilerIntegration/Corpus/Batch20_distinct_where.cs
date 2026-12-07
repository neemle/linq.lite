#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head distinct-where): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_distinct_where()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("distinct-where-count", () => Show(a.Distinct().Where(v => T("w", v) > 1).Count())); Value("distinct-where-count-log", TakeLog());
        Outcome("distinct-where-count-pred", () => Show(a.Distinct().Where(v => T("w", v) > 1).Count(v => T("p", v) > 2))); Value("distinct-where-count-pred-log", TakeLog());
        Outcome("distinct-where-longcount", () => Show(a.Distinct().Where(v => T("w", v) > 1).LongCount())); Value("distinct-where-longcount-log", TakeLog());
        Outcome("distinct-where-any", () => Show(a.Distinct().Where(v => T("w", v) > 1).Any())); Value("distinct-where-any-log", TakeLog());
        Outcome("distinct-where-any-pred", () => Show(a.Distinct().Where(v => T("w", v) > 1).Any(v => T("p", v) > 3))); Value("distinct-where-any-pred-log", TakeLog());
        Outcome("distinct-where-all", () => Show(a.Distinct().Where(v => T("w", v) > 1).All(v => T("p", v) > 0))); Value("distinct-where-all-log", TakeLog());
        Outcome("distinct-where-first", () => Show(a.Distinct().Where(v => T("w", v) > 1).First())); Value("distinct-where-first-log", TakeLog());
        Outcome("distinct-where-first-pred", () => Show(a.Distinct().Where(v => T("w", v) > 1).First(v => T("p", v) > 3))); Value("distinct-where-first-pred-log", TakeLog());
        Outcome("distinct-where-firstordefault", () => Show(a.Distinct().Where(v => T("w", v) > 1).FirstOrDefault())); Value("distinct-where-firstordefault-log", TakeLog());
        Outcome("distinct-where-last", () => Show(a.Distinct().Where(v => T("w", v) > 1).Last())); Value("distinct-where-last-log", TakeLog());
        Outcome("distinct-where-single-pred", () => Show(a.Distinct().Where(v => T("w", v) > 1).Single(v => T("p", v) > 0))); Value("distinct-where-single-pred-log", TakeLog());
        Outcome("distinct-where-elementat", () => Show(a.Distinct().Where(v => T("w", v) > 1).ElementAt(2))); Value("distinct-where-elementat-log", TakeLog());
        Outcome("distinct-where-contains", () => Show(a.Distinct().Where(v => T("w", v) > 1).Contains(14))); Value("distinct-where-contains-log", TakeLog());
        Outcome("distinct-where-sum", () => Show(a.Distinct().Where(v => T("w", v) > 1).Sum())); Value("distinct-where-sum-log", TakeLog());
        Outcome("distinct-where-sum-selector", () => Show(a.Distinct().Where(v => T("w", v) > 1).Sum(v => T("sel", v)))); Value("distinct-where-sum-selector-log", TakeLog());
        Outcome("distinct-where-max", () => Show(a.Distinct().Where(v => T("w", v) > 1).Max())); Value("distinct-where-max-log", TakeLog());
        Outcome("distinct-where-min-selector", () => Show(a.Distinct().Where(v => T("w", v) > 1).Min(v => T("sel", v)))); Value("distinct-where-min-selector-log", TakeLog());
        Outcome("distinct-where-average-selector", () => Show(a.Distinct().Where(v => T("w", v) > 1).Average(v => T("sel", v)))); Value("distinct-where-average-selector-log", TakeLog());
        Outcome("distinct-where-aggregate", () => Show(a.Distinct().Where(v => T("w", v) > 1).Aggregate((s, v) => T("ag", s + v)))); Value("distinct-where-aggregate-log", TakeLog());
        Outcome("distinct-where-aggregate-seed", () => Show(a.Distinct().Where(v => T("w", v) > 1).Aggregate(0, (s, v) => T("ag", s + v)))); Value("distinct-where-aggregate-seed-log", TakeLog());
        Outcome("distinct-where-aggregate-result", () => Show(a.Distinct().Where(v => T("w", v) > 1).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("distinct-where-aggregate-result-log", TakeLog());
        Outcome("distinct-where-tohashset", () => Show(a.Distinct().Where(v => T("w", v) > 1).ToHashSet())); Value("distinct-where-tohashset-log", TakeLog());
        Outcome("distinct-where-todictionary", () => Show(a.Distinct().Where(v => T("w", v) > 1).ToDictionary(v => T("dk", v)))); Value("distinct-where-todictionary-log", TakeLog());
        Outcome("distinct-where-toarray", () => Show(a.Distinct().Where(v => T("w", v) > 1).ToArray())); Value("distinct-where-toarray-log", TakeLog());
        Outcome("distinct-where-tolist", () => Show(a.Distinct().Where(v => T("w", v) > 1).ToList())); Value("distinct-where-tolist-log", TakeLog());
        Outcome("distinct-where-longcount-pred", () => Show(a.Distinct().Where(v => T("w", v) > 1).LongCount(v => T("p", v) > 2))); Value("distinct-where-longcount-pred-log", TakeLog());
        Outcome("distinct-where-firstordefault-pred", () => Show(a.Distinct().Where(v => T("w", v) > 1).FirstOrDefault(v => T("p", v) > 3))); Value("distinct-where-firstordefault-pred-log", TakeLog());
        Outcome("distinct-where-firstordefault-default", () => Show(a.Distinct().Where(v => T("w", v) > 1).FirstOrDefault(-1))); Value("distinct-where-firstordefault-default-log", TakeLog());
        Outcome("distinct-where-firstordefault-pred-default", () => Show(a.Distinct().Where(v => T("w", v) > 1).FirstOrDefault(v => T("p", v) > 100, -1))); Value("distinct-where-firstordefault-pred-default-log", TakeLog());
        Outcome("distinct-where-last-pred", () => Show(a.Distinct().Where(v => T("w", v) > 1).Last(v => T("p", v) > 3))); Value("distinct-where-last-pred-log", TakeLog());
        Outcome("distinct-where-lastordefault", () => Show(a.Distinct().Where(v => T("w", v) > 1).LastOrDefault())); Value("distinct-where-lastordefault-log", TakeLog());
        Outcome("distinct-where-lastordefault-pred-default", () => Show(a.Distinct().Where(v => T("w", v) > 1).LastOrDefault(v => T("p", v) > 100, -1))); Value("distinct-where-lastordefault-pred-default-log", TakeLog());
        Outcome("distinct-where-single", () => Show(a.Distinct().Where(v => T("w", v) > 1).Single())); Value("distinct-where-single-log", TakeLog());
        Outcome("distinct-where-singleordefault", () => Show(a.Distinct().Where(v => T("w", v) > 1).SingleOrDefault())); Value("distinct-where-singleordefault-log", TakeLog());
        Outcome("distinct-where-singleordefault-pred", () => Show(a.Distinct().Where(v => T("w", v) > 1).SingleOrDefault(v => T("p", v) == 14))); Value("distinct-where-singleordefault-pred-log", TakeLog());
        Outcome("distinct-where-singleordefault-default", () => Show(a.Distinct().Where(v => T("w", v) > 1).SingleOrDefault(-1))); Value("distinct-where-singleordefault-default-log", TakeLog());
        Outcome("distinct-where-singleordefault-pred-default", () => Show(a.Distinct().Where(v => T("w", v) > 1).SingleOrDefault(v => T("p", v) > 100, -1))); Value("distinct-where-singleordefault-pred-default-log", TakeLog());
        Outcome("distinct-where-elementatordefault", () => Show(a.Distinct().Where(v => T("w", v) > 1).ElementAtOrDefault(20))); Value("distinct-where-elementatordefault-log", TakeLog());
        Outcome("distinct-where-max-selector", () => Show(a.Distinct().Where(v => T("w", v) > 1).Max(v => T("sel", v)))); Value("distinct-where-max-selector-log", TakeLog());
        Outcome("distinct-where-min", () => Show(a.Distinct().Where(v => T("w", v) > 1).Min())); Value("distinct-where-min-log", TakeLog());
        Outcome("distinct-where-average", () => Show(a.Distinct().Where(v => T("w", v) > 1).Average())); Value("distinct-where-average-log", TakeLog());
        Outcome("distinct-where-minby", () => Show(a.Distinct().Where(v => T("w", v) > 1).MinBy(v => T("mk", v % 3)))); Value("distinct-where-minby-log", TakeLog());
        Outcome("distinct-where-maxby", () => Show(a.Distinct().Where(v => T("w", v) > 1).MaxBy(v => T("mk", v % 3)))); Value("distinct-where-maxby-log", TakeLog());
        Outcome("distinct-where-todictionary-element", () => Show(a.Distinct().Where(v => T("w", v) > 1).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("distinct-where-todictionary-element-log", TakeLog());
        Outcome("distinct-where-tohashset-comparer", () => Show(a.Distinct().Where(v => T("w", v) > 1).ToHashSet(tc))); Value("distinct-where-tohashset-comparer-log", TakeLog());
        Outcome("distinct-where-tohashset-comparer-default", () => Show(a.Distinct().Where(v => T("w", v) > 1).ToHashSet(EqualityComparer<int>.Default))); Value("distinct-where-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("distinct-where-contains-comparer", () => Show(a.Distinct().Where(v => T("w", v) > 1).Contains(14, tc))); Value("distinct-where-contains-comparer-log", TakeLog());
        Outcome("distinct-where-contains-comparer-default", () => Show(a.Distinct().Where(v => T("w", v) > 1).Contains(14, EqualityComparer<int>.Default))); Value("distinct-where-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("distinct-where-sequenceequal", () => Show(a.Distinct().Where(v => T("w", v) > 1).SequenceEqual(new[] { 4, 1, 3 }))); Value("distinct-where-sequenceequal-log", TakeLog()); // fallback
    }
}
