#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head defaultifempty): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_defaultifempty()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("defaultifempty-count", () => Show(a.DefaultIfEmpty(9).Count())); Value("defaultifempty-count-log", TakeLog()); // fallback
        Outcome("defaultifempty-count-pred", () => Show(a.DefaultIfEmpty(9).Count(v => T("p", v) > 2))); Value("defaultifempty-count-pred-log", TakeLog()); // fallback
        Outcome("defaultifempty-longcount", () => Show(a.DefaultIfEmpty(9).LongCount())); Value("defaultifempty-longcount-log", TakeLog()); // fallback
        Outcome("defaultifempty-any", () => Show(a.DefaultIfEmpty(9).Any())); Value("defaultifempty-any-log", TakeLog()); // fallback
        Outcome("defaultifempty-any-pred", () => Show(a.DefaultIfEmpty(9).Any(v => T("p", v) > 3))); Value("defaultifempty-any-pred-log", TakeLog()); // fallback
        Outcome("defaultifempty-all", () => Show(a.DefaultIfEmpty(9).All(v => T("p", v) > 0))); Value("defaultifempty-all-log", TakeLog()); // fallback
        Outcome("defaultifempty-first", () => Show(a.DefaultIfEmpty(9).First())); Value("defaultifempty-first-log", TakeLog()); // fallback
        Outcome("defaultifempty-first-pred", () => Show(a.DefaultIfEmpty(9).First(v => T("p", v) > 3))); Value("defaultifempty-first-pred-log", TakeLog()); // fallback
        Outcome("defaultifempty-firstordefault", () => Show(a.DefaultIfEmpty(9).FirstOrDefault())); Value("defaultifempty-firstordefault-log", TakeLog()); // fallback
        Outcome("defaultifempty-last", () => Show(a.DefaultIfEmpty(9).Last())); Value("defaultifempty-last-log", TakeLog()); // fallback
        Outcome("defaultifempty-single-pred", () => Show(a.DefaultIfEmpty(9).Single(v => T("p", v) > 0))); Value("defaultifempty-single-pred-log", TakeLog()); // fallback
        Outcome("defaultifempty-elementat", () => Show(a.DefaultIfEmpty(9).ElementAt(2))); Value("defaultifempty-elementat-log", TakeLog()); // fallback
        Outcome("defaultifempty-contains", () => Show(a.DefaultIfEmpty(9).Contains(14))); Value("defaultifempty-contains-log", TakeLog()); // fallback
        Outcome("defaultifempty-sum", () => Show(a.DefaultIfEmpty(9).Sum())); Value("defaultifempty-sum-log", TakeLog()); // fallback
        Outcome("defaultifempty-sum-selector", () => Show(a.DefaultIfEmpty(9).Sum(v => T("sel", v)))); Value("defaultifempty-sum-selector-log", TakeLog()); // fallback
        Outcome("defaultifempty-max", () => Show(a.DefaultIfEmpty(9).Max())); Value("defaultifempty-max-log", TakeLog()); // fallback
        Outcome("defaultifempty-min-selector", () => Show(a.DefaultIfEmpty(9).Min(v => T("sel", v)))); Value("defaultifempty-min-selector-log", TakeLog()); // fallback
        Outcome("defaultifempty-average-selector", () => Show(a.DefaultIfEmpty(9).Average(v => T("sel", v)))); Value("defaultifempty-average-selector-log", TakeLog()); // fallback
        Outcome("defaultifempty-aggregate", () => Show(a.DefaultIfEmpty(9).Aggregate((s, v) => T("ag", s + v)))); Value("defaultifempty-aggregate-log", TakeLog()); // fallback
        Outcome("defaultifempty-aggregate-seed", () => Show(a.DefaultIfEmpty(9).Aggregate(0, (s, v) => T("ag", s + v)))); Value("defaultifempty-aggregate-seed-log", TakeLog()); // fallback
        Outcome("defaultifempty-aggregate-result", () => Show(a.DefaultIfEmpty(9).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("defaultifempty-aggregate-result-log", TakeLog()); // fallback
        Outcome("defaultifempty-tohashset", () => Show(a.DefaultIfEmpty(9).ToHashSet())); Value("defaultifempty-tohashset-log", TakeLog()); // fallback
        Outcome("defaultifempty-todictionary", () => Show(a.DefaultIfEmpty(9).ToDictionary(v => T("dk", v)))); Value("defaultifempty-todictionary-log", TakeLog()); // fallback
        Outcome("defaultifempty-toarray", () => Show(a.DefaultIfEmpty(9).ToArray())); Value("defaultifempty-toarray-log", TakeLog());
        Outcome("defaultifempty-tolist", () => Show(a.DefaultIfEmpty(9).ToList())); Value("defaultifempty-tolist-log", TakeLog());
        Outcome("defaultifempty-longcount-pred", () => Show(a.DefaultIfEmpty(9).LongCount(v => T("p", v) > 2))); Value("defaultifempty-longcount-pred-log", TakeLog()); // fallback
        Outcome("defaultifempty-firstordefault-pred", () => Show(a.DefaultIfEmpty(9).FirstOrDefault(v => T("p", v) > 3))); Value("defaultifempty-firstordefault-pred-log", TakeLog()); // fallback
        Outcome("defaultifempty-firstordefault-default", () => Show(a.DefaultIfEmpty(9).FirstOrDefault(-1))); Value("defaultifempty-firstordefault-default-log", TakeLog()); // fallback
        Outcome("defaultifempty-firstordefault-pred-default", () => Show(a.DefaultIfEmpty(9).FirstOrDefault(v => T("p", v) > 100, -1))); Value("defaultifempty-firstordefault-pred-default-log", TakeLog()); // fallback
        Outcome("defaultifempty-last-pred", () => Show(a.DefaultIfEmpty(9).Last(v => T("p", v) > 3))); Value("defaultifempty-last-pred-log", TakeLog()); // fallback
        Outcome("defaultifempty-lastordefault", () => Show(a.DefaultIfEmpty(9).LastOrDefault())); Value("defaultifempty-lastordefault-log", TakeLog()); // fallback
        Outcome("defaultifempty-lastordefault-pred-default", () => Show(a.DefaultIfEmpty(9).LastOrDefault(v => T("p", v) > 100, -1))); Value("defaultifempty-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("defaultifempty-single", () => Show(a.DefaultIfEmpty(9).Single())); Value("defaultifempty-single-log", TakeLog()); // fallback
        Outcome("defaultifempty-singleordefault", () => Show(a.DefaultIfEmpty(9).SingleOrDefault())); Value("defaultifempty-singleordefault-log", TakeLog()); // fallback
        Outcome("defaultifempty-singleordefault-pred", () => Show(a.DefaultIfEmpty(9).SingleOrDefault(v => T("p", v) == 14))); Value("defaultifempty-singleordefault-pred-log", TakeLog()); // fallback
        Outcome("defaultifempty-singleordefault-default", () => Show(a.DefaultIfEmpty(9).SingleOrDefault(-1))); Value("defaultifempty-singleordefault-default-log", TakeLog()); // fallback
        Outcome("defaultifempty-singleordefault-pred-default", () => Show(a.DefaultIfEmpty(9).SingleOrDefault(v => T("p", v) > 100, -1))); Value("defaultifempty-singleordefault-pred-default-log", TakeLog()); // fallback
        Outcome("defaultifempty-elementatordefault", () => Show(a.DefaultIfEmpty(9).ElementAtOrDefault(20))); Value("defaultifempty-elementatordefault-log", TakeLog()); // fallback
        Outcome("defaultifempty-max-selector", () => Show(a.DefaultIfEmpty(9).Max(v => T("sel", v)))); Value("defaultifempty-max-selector-log", TakeLog()); // fallback
        Outcome("defaultifempty-min", () => Show(a.DefaultIfEmpty(9).Min())); Value("defaultifempty-min-log", TakeLog()); // fallback
        Outcome("defaultifempty-average", () => Show(a.DefaultIfEmpty(9).Average())); Value("defaultifempty-average-log", TakeLog()); // fallback
        Outcome("defaultifempty-minby", () => Show(a.DefaultIfEmpty(9).MinBy(v => T("mk", v % 3)))); Value("defaultifempty-minby-log", TakeLog()); // fallback
        Outcome("defaultifempty-maxby", () => Show(a.DefaultIfEmpty(9).MaxBy(v => T("mk", v % 3)))); Value("defaultifempty-maxby-log", TakeLog()); // fallback
        Outcome("defaultifempty-todictionary-element", () => Show(a.DefaultIfEmpty(9).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("defaultifempty-todictionary-element-log", TakeLog()); // fallback
        Outcome("defaultifempty-tohashset-comparer", () => Show(a.DefaultIfEmpty(9).ToHashSet(tc))); Value("defaultifempty-tohashset-comparer-log", TakeLog()); // fallback
        Outcome("defaultifempty-tohashset-comparer-default", () => Show(a.DefaultIfEmpty(9).ToHashSet(EqualityComparer<int>.Default))); Value("defaultifempty-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("defaultifempty-contains-comparer", () => Show(a.DefaultIfEmpty(9).Contains(14, tc))); Value("defaultifempty-contains-comparer-log", TakeLog()); // fallback
        Outcome("defaultifempty-contains-comparer-default", () => Show(a.DefaultIfEmpty(9).Contains(14, EqualityComparer<int>.Default))); Value("defaultifempty-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("defaultifempty-sequenceequal", () => Show(a.DefaultIfEmpty(9).SequenceEqual(new[] { 4, 1, 3 }))); Value("defaultifempty-sequenceequal-log", TakeLog()); // fallback
    }
}
