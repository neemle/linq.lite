#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Sources and simple stages, head enumerable): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_enumerable()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("enumerable-count", () => Show(ea.Count())); Value("enumerable-count-log", TakeLog()); // fallback
        Outcome("enumerable-count-pred", () => Show(ea.Count(v => T("p", v) > 2))); Value("enumerable-count-pred-log", TakeLog());
        Outcome("enumerable-longcount", () => Show(ea.LongCount())); Value("enumerable-longcount-log", TakeLog()); // fallback
        Outcome("enumerable-any", () => Show(ea.Any())); Value("enumerable-any-log", TakeLog()); // fallback
        Outcome("enumerable-any-pred", () => Show(ea.Any(v => T("p", v) > 3))); Value("enumerable-any-pred-log", TakeLog());
        Outcome("enumerable-all", () => Show(ea.All(v => T("p", v) > 0))); Value("enumerable-all-log", TakeLog());
        Outcome("enumerable-first", () => Show(ea.First())); Value("enumerable-first-log", TakeLog());
        Outcome("enumerable-first-pred", () => Show(ea.First(v => T("p", v) > 3))); Value("enumerable-first-pred-log", TakeLog());
        Outcome("enumerable-firstordefault", () => Show(ea.FirstOrDefault())); Value("enumerable-firstordefault-log", TakeLog());
        Outcome("enumerable-last", () => Show(ea.Last())); Value("enumerable-last-log", TakeLog());
        Outcome("enumerable-single-pred", () => Show(ea.Single(v => T("p", v) > 0))); Value("enumerable-single-pred-log", TakeLog());
        Outcome("enumerable-elementat", () => Show(ea.ElementAt(2))); Value("enumerable-elementat-log", TakeLog());
        Outcome("enumerable-contains", () => Show(ea.Contains(14))); Value("enumerable-contains-log", TakeLog());
        Outcome("enumerable-sum", () => Show(ea.Sum())); Value("enumerable-sum-log", TakeLog()); // fallback
        Outcome("enumerable-sum-selector", () => Show(ea.Sum(v => T("sel", v)))); Value("enumerable-sum-selector-log", TakeLog());
        Outcome("enumerable-max", () => Show(ea.Max())); Value("enumerable-max-log", TakeLog()); // fallback
        Outcome("enumerable-min-selector", () => Show(ea.Min(v => T("sel", v)))); Value("enumerable-min-selector-log", TakeLog());
        Outcome("enumerable-average-selector", () => Show(ea.Average(v => T("sel", v)))); Value("enumerable-average-selector-log", TakeLog());
        Outcome("enumerable-aggregate", () => Show(ea.Aggregate((s, v) => T("ag", s + v)))); Value("enumerable-aggregate-log", TakeLog());
        Outcome("enumerable-aggregate-seed", () => Show(ea.Aggregate(0, (s, v) => T("ag", s + v)))); Value("enumerable-aggregate-seed-log", TakeLog());
        Outcome("enumerable-aggregate-result", () => Show(ea.Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("enumerable-aggregate-result-log", TakeLog());
        Outcome("enumerable-tohashset", () => Show(ea.ToHashSet())); Value("enumerable-tohashset-log", TakeLog());
        Outcome("enumerable-todictionary", () => Show(ea.ToDictionary(v => T("dk", v)))); Value("enumerable-todictionary-log", TakeLog());
        Outcome("enumerable-toarray", () => Show(ea.ToArray())); Value("enumerable-toarray-log", TakeLog());
        Outcome("enumerable-tolist", () => Show(ea.ToList())); Value("enumerable-tolist-log", TakeLog());
        Outcome("enumerable-longcount-pred", () => Show(ea.LongCount(v => T("p", v) > 2))); Value("enumerable-longcount-pred-log", TakeLog());
        Outcome("enumerable-firstordefault-pred", () => Show(ea.FirstOrDefault(v => T("p", v) > 3))); Value("enumerable-firstordefault-pred-log", TakeLog());
        Outcome("enumerable-firstordefault-default", () => Show(ea.FirstOrDefault(-1))); Value("enumerable-firstordefault-default-log", TakeLog());
        Outcome("enumerable-firstordefault-pred-default", () => Show(ea.FirstOrDefault(v => T("p", v) > 100, -1))); Value("enumerable-firstordefault-pred-default-log", TakeLog());
        Outcome("enumerable-last-pred", () => Show(ea.Last(v => T("p", v) > 3))); Value("enumerable-last-pred-log", TakeLog());
        Outcome("enumerable-lastordefault", () => Show(ea.LastOrDefault())); Value("enumerable-lastordefault-log", TakeLog());
        Outcome("enumerable-lastordefault-pred-default", () => Show(ea.LastOrDefault(v => T("p", v) > 100, -1))); Value("enumerable-lastordefault-pred-default-log", TakeLog());
        Outcome("enumerable-single", () => Show(ea.Single())); Value("enumerable-single-log", TakeLog());
        Outcome("enumerable-singleordefault", () => Show(ea.SingleOrDefault())); Value("enumerable-singleordefault-log", TakeLog());
        Outcome("enumerable-singleordefault-pred", () => Show(ea.SingleOrDefault(v => T("p", v) == 14))); Value("enumerable-singleordefault-pred-log", TakeLog());
        Outcome("enumerable-singleordefault-default", () => Show(ea.SingleOrDefault(-1))); Value("enumerable-singleordefault-default-log", TakeLog());
        Outcome("enumerable-singleordefault-pred-default", () => Show(ea.SingleOrDefault(v => T("p", v) > 100, -1))); Value("enumerable-singleordefault-pred-default-log", TakeLog());
        Outcome("enumerable-elementatordefault", () => Show(ea.ElementAtOrDefault(20))); Value("enumerable-elementatordefault-log", TakeLog());
        Outcome("enumerable-max-selector", () => Show(ea.Max(v => T("sel", v)))); Value("enumerable-max-selector-log", TakeLog());
        Outcome("enumerable-min", () => Show(ea.Min())); Value("enumerable-min-log", TakeLog()); // fallback
        Outcome("enumerable-average", () => Show(ea.Average())); Value("enumerable-average-log", TakeLog()); // fallback
        Outcome("enumerable-minby", () => Show(ea.MinBy(v => T("mk", v % 3)))); Value("enumerable-minby-log", TakeLog());
        Outcome("enumerable-maxby", () => Show(ea.MaxBy(v => T("mk", v % 3)))); Value("enumerable-maxby-log", TakeLog());
        Outcome("enumerable-todictionary-element", () => Show(ea.ToDictionary(v => T("dk", v), v => T("de", v)))); Value("enumerable-todictionary-element-log", TakeLog());
        Outcome("enumerable-tohashset-comparer", () => Show(ea.ToHashSet(tc))); Value("enumerable-tohashset-comparer-log", TakeLog()); // fallback
        Outcome("enumerable-tohashset-comparer-default", () => Show(ea.ToHashSet(EqualityComparer<int>.Default))); Value("enumerable-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("enumerable-contains-comparer", () => Show(ea.Contains(14, tc))); Value("enumerable-contains-comparer-log", TakeLog());
        Outcome("enumerable-contains-comparer-default", () => Show(ea.Contains(14, EqualityComparer<int>.Default))); Value("enumerable-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("enumerable-sequenceequal", () => Show(ea.SequenceEqual(new[] { 4, 1, 3 }))); Value("enumerable-sequenceequal-log", TakeLog()); // fallback
    }
}
