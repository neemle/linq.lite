#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Sources and simple stages, head array): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_array()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("array-count", () => Show(a.Count())); Value("array-count-log", TakeLog());
        Outcome("array-count-pred", () => Show(a.Count(v => T("p", v) > 2))); Value("array-count-pred-log", TakeLog());
        Outcome("array-longcount", () => Show(a.LongCount())); Value("array-longcount-log", TakeLog());
        Outcome("array-any", () => Show(a.Any())); Value("array-any-log", TakeLog());
        Outcome("array-any-pred", () => Show(a.Any(v => T("p", v) > 3))); Value("array-any-pred-log", TakeLog());
        Outcome("array-all", () => Show(a.All(v => T("p", v) > 0))); Value("array-all-log", TakeLog());
        Outcome("array-first", () => Show(a.First())); Value("array-first-log", TakeLog());
        Outcome("array-first-pred", () => Show(a.First(v => T("p", v) > 3))); Value("array-first-pred-log", TakeLog());
        Outcome("array-firstordefault", () => Show(a.FirstOrDefault())); Value("array-firstordefault-log", TakeLog());
        Outcome("array-last", () => Show(a.Last())); Value("array-last-log", TakeLog());
        Outcome("array-single-pred", () => Show(a.Single(v => T("p", v) > 0))); Value("array-single-pred-log", TakeLog());
        Outcome("array-elementat", () => Show(a.ElementAt(2))); Value("array-elementat-log", TakeLog());
        Outcome("array-contains", () => Show(a.Contains(14))); Value("array-contains-log", TakeLog());
        Outcome("array-sum", () => Show(a.Sum())); Value("array-sum-log", TakeLog()); // fallback
        Outcome("array-sum-selector", () => Show(a.Sum(v => T("sel", v)))); Value("array-sum-selector-log", TakeLog());
        Outcome("array-max", () => Show(a.Max())); Value("array-max-log", TakeLog()); // fallback
        Outcome("array-min-selector", () => Show(a.Min(v => T("sel", v)))); Value("array-min-selector-log", TakeLog());
        Outcome("array-average-selector", () => Show(a.Average(v => T("sel", v)))); Value("array-average-selector-log", TakeLog());
        Outcome("array-aggregate", () => Show(a.Aggregate((s, v) => T("ag", s + v)))); Value("array-aggregate-log", TakeLog());
        Outcome("array-aggregate-seed", () => Show(a.Aggregate(0, (s, v) => T("ag", s + v)))); Value("array-aggregate-seed-log", TakeLog());
        Outcome("array-aggregate-result", () => Show(a.Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("array-aggregate-result-log", TakeLog());
        Outcome("array-tohashset", () => Show(a.ToHashSet())); Value("array-tohashset-log", TakeLog());
        Outcome("array-todictionary", () => Show(a.ToDictionary(v => T("dk", v)))); Value("array-todictionary-log", TakeLog());
        Outcome("array-toarray", () => Show(a.ToArray())); Value("array-toarray-log", TakeLog());
        Outcome("array-tolist", () => Show(a.ToList())); Value("array-tolist-log", TakeLog());
        Outcome("array-longcount-pred", () => Show(a.LongCount(v => T("p", v) > 2))); Value("array-longcount-pred-log", TakeLog());
        Outcome("array-firstordefault-pred", () => Show(a.FirstOrDefault(v => T("p", v) > 3))); Value("array-firstordefault-pred-log", TakeLog());
        Outcome("array-firstordefault-default", () => Show(a.FirstOrDefault(-1))); Value("array-firstordefault-default-log", TakeLog());
        Outcome("array-firstordefault-pred-default", () => Show(a.FirstOrDefault(v => T("p", v) > 100, -1))); Value("array-firstordefault-pred-default-log", TakeLog());
        Outcome("array-last-pred", () => Show(a.Last(v => T("p", v) > 3))); Value("array-last-pred-log", TakeLog());
        Outcome("array-lastordefault", () => Show(a.LastOrDefault())); Value("array-lastordefault-log", TakeLog());
        Outcome("array-lastordefault-pred-default", () => Show(a.LastOrDefault(v => T("p", v) > 100, -1))); Value("array-lastordefault-pred-default-log", TakeLog());
        Outcome("array-single", () => Show(a.Single())); Value("array-single-log", TakeLog());
        Outcome("array-singleordefault", () => Show(a.SingleOrDefault())); Value("array-singleordefault-log", TakeLog());
        Outcome("array-singleordefault-pred", () => Show(a.SingleOrDefault(v => T("p", v) == 14))); Value("array-singleordefault-pred-log", TakeLog());
        Outcome("array-singleordefault-default", () => Show(a.SingleOrDefault(-1))); Value("array-singleordefault-default-log", TakeLog());
        Outcome("array-singleordefault-pred-default", () => Show(a.SingleOrDefault(v => T("p", v) > 100, -1))); Value("array-singleordefault-pred-default-log", TakeLog());
        Outcome("array-elementatordefault", () => Show(a.ElementAtOrDefault(20))); Value("array-elementatordefault-log", TakeLog());
        Outcome("array-max-selector", () => Show(a.Max(v => T("sel", v)))); Value("array-max-selector-log", TakeLog());
        Outcome("array-min", () => Show(a.Min())); Value("array-min-log", TakeLog()); // fallback
        Outcome("array-average", () => Show(a.Average())); Value("array-average-log", TakeLog()); // fallback
        Outcome("array-minby", () => Show(a.MinBy(v => T("mk", v % 3)))); Value("array-minby-log", TakeLog());
        Outcome("array-maxby", () => Show(a.MaxBy(v => T("mk", v % 3)))); Value("array-maxby-log", TakeLog());
        Outcome("array-todictionary-element", () => Show(a.ToDictionary(v => T("dk", v), v => T("de", v)))); Value("array-todictionary-element-log", TakeLog());
        Outcome("array-tohashset-comparer", () => Show(a.ToHashSet(tc))); Value("array-tohashset-comparer-log", TakeLog()); // fallback
        Outcome("array-tohashset-comparer-default", () => Show(a.ToHashSet(EqualityComparer<int>.Default))); Value("array-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("array-contains-comparer", () => Show(a.Contains(14, tc))); Value("array-contains-comparer-log", TakeLog());
        Outcome("array-contains-comparer-default", () => Show(a.Contains(14, EqualityComparer<int>.Default))); Value("array-contains-comparer-default-log", TakeLog());
        Outcome("array-sequenceequal", () => Show(a.SequenceEqual(new[] { 4, 1, 3 }))); Value("array-sequenceequal-log", TakeLog());
    }
}
