#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Sources and simple stages, head list): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_list()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("list-count", () => Show(la.Count())); Value("list-count-log", TakeLog());
        Outcome("list-count-pred", () => Show(la.Count(v => T("p", v) > 2))); Value("list-count-pred-log", TakeLog());
        Outcome("list-longcount", () => Show(la.LongCount())); Value("list-longcount-log", TakeLog());
        Outcome("list-any", () => Show(la.Any())); Value("list-any-log", TakeLog());
        Outcome("list-any-pred", () => Show(la.Any(v => T("p", v) > 3))); Value("list-any-pred-log", TakeLog());
        Outcome("list-all", () => Show(la.All(v => T("p", v) > 0))); Value("list-all-log", TakeLog());
        Outcome("list-first", () => Show(la.First())); Value("list-first-log", TakeLog());
        Outcome("list-first-pred", () => Show(la.First(v => T("p", v) > 3))); Value("list-first-pred-log", TakeLog());
        Outcome("list-firstordefault", () => Show(la.FirstOrDefault())); Value("list-firstordefault-log", TakeLog());
        Outcome("list-last", () => Show(la.Last())); Value("list-last-log", TakeLog());
        Outcome("list-single-pred", () => Show(la.Single(v => T("p", v) > 0))); Value("list-single-pred-log", TakeLog());
        Outcome("list-elementat", () => Show(la.ElementAt(2))); Value("list-elementat-log", TakeLog());
        Outcome("list-contains", () => Show(la.Contains(14))); Value("list-contains-log", TakeLog());
        Outcome("list-sum", () => Show(la.Sum())); Value("list-sum-log", TakeLog()); // fallback
        Outcome("list-sum-selector", () => Show(la.Sum(v => T("sel", v)))); Value("list-sum-selector-log", TakeLog());
        Outcome("list-max", () => Show(la.Max())); Value("list-max-log", TakeLog()); // fallback
        Outcome("list-min-selector", () => Show(la.Min(v => T("sel", v)))); Value("list-min-selector-log", TakeLog());
        Outcome("list-average-selector", () => Show(la.Average(v => T("sel", v)))); Value("list-average-selector-log", TakeLog());
        Outcome("list-aggregate", () => Show(la.Aggregate((s, v) => T("ag", s + v)))); Value("list-aggregate-log", TakeLog());
        Outcome("list-aggregate-seed", () => Show(la.Aggregate(0, (s, v) => T("ag", s + v)))); Value("list-aggregate-seed-log", TakeLog());
        Outcome("list-aggregate-result", () => Show(la.Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("list-aggregate-result-log", TakeLog());
        Outcome("list-tohashset", () => Show(la.ToHashSet())); Value("list-tohashset-log", TakeLog());
        Outcome("list-todictionary", () => Show(la.ToDictionary(v => T("dk", v)))); Value("list-todictionary-log", TakeLog());
        Outcome("list-toarray", () => Show(la.ToArray())); Value("list-toarray-log", TakeLog());
        Outcome("list-tolist", () => Show(la.ToList())); Value("list-tolist-log", TakeLog());
        Outcome("list-longcount-pred", () => Show(la.LongCount(v => T("p", v) > 2))); Value("list-longcount-pred-log", TakeLog());
        Outcome("list-firstordefault-pred", () => Show(la.FirstOrDefault(v => T("p", v) > 3))); Value("list-firstordefault-pred-log", TakeLog());
        Outcome("list-firstordefault-default", () => Show(la.FirstOrDefault(-1))); Value("list-firstordefault-default-log", TakeLog());
        Outcome("list-firstordefault-pred-default", () => Show(la.FirstOrDefault(v => T("p", v) > 100, -1))); Value("list-firstordefault-pred-default-log", TakeLog());
        Outcome("list-last-pred", () => Show(la.Last(v => T("p", v) > 3))); Value("list-last-pred-log", TakeLog());
        Outcome("list-lastordefault", () => Show(la.LastOrDefault())); Value("list-lastordefault-log", TakeLog());
        Outcome("list-lastordefault-pred-default", () => Show(la.LastOrDefault(v => T("p", v) > 100, -1))); Value("list-lastordefault-pred-default-log", TakeLog());
        Outcome("list-single", () => Show(la.Single())); Value("list-single-log", TakeLog());
        Outcome("list-singleordefault", () => Show(la.SingleOrDefault())); Value("list-singleordefault-log", TakeLog());
        Outcome("list-singleordefault-pred", () => Show(la.SingleOrDefault(v => T("p", v) == 14))); Value("list-singleordefault-pred-log", TakeLog());
        Outcome("list-singleordefault-default", () => Show(la.SingleOrDefault(-1))); Value("list-singleordefault-default-log", TakeLog());
        Outcome("list-singleordefault-pred-default", () => Show(la.SingleOrDefault(v => T("p", v) > 100, -1))); Value("list-singleordefault-pred-default-log", TakeLog());
        Outcome("list-elementatordefault", () => Show(la.ElementAtOrDefault(20))); Value("list-elementatordefault-log", TakeLog());
        Outcome("list-max-selector", () => Show(la.Max(v => T("sel", v)))); Value("list-max-selector-log", TakeLog());
        Outcome("list-min", () => Show(la.Min())); Value("list-min-log", TakeLog()); // fallback
        Outcome("list-average", () => Show(la.Average())); Value("list-average-log", TakeLog()); // fallback
        Outcome("list-minby", () => Show(la.MinBy(v => T("mk", v % 3)))); Value("list-minby-log", TakeLog());
        Outcome("list-maxby", () => Show(la.MaxBy(v => T("mk", v % 3)))); Value("list-maxby-log", TakeLog());
        Outcome("list-todictionary-element", () => Show(la.ToDictionary(v => T("dk", v), v => T("de", v)))); Value("list-todictionary-element-log", TakeLog());
        Outcome("list-tohashset-comparer", () => Show(la.ToHashSet(tc))); Value("list-tohashset-comparer-log", TakeLog()); // fallback
        Outcome("list-tohashset-comparer-default", () => Show(la.ToHashSet(EqualityComparer<int>.Default))); Value("list-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("list-contains-comparer", () => Show(la.Contains(14, tc))); Value("list-contains-comparer-log", TakeLog());
        Outcome("list-contains-comparer-default", () => Show(la.Contains(14, EqualityComparer<int>.Default))); Value("list-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("list-sequenceequal", () => Show(la.SequenceEqual(new[] { 4, 1, 3 }))); Value("list-sequenceequal-log", TakeLog()); // fallback
    }
}
