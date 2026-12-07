#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head concat): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_concat()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("concat-count", () => Show(a.Concat(b).Count())); Value("concat-count-log", TakeLog());
        Outcome("concat-count-pred", () => Show(a.Concat(b).Count(v => T("p", v) > 2))); Value("concat-count-pred-log", TakeLog());
        Outcome("concat-longcount", () => Show(a.Concat(b).LongCount())); Value("concat-longcount-log", TakeLog());
        Outcome("concat-any", () => Show(a.Concat(b).Any())); Value("concat-any-log", TakeLog());
        Outcome("concat-any-pred", () => Show(a.Concat(b).Any(v => T("p", v) > 3))); Value("concat-any-pred-log", TakeLog());
        Outcome("concat-all", () => Show(a.Concat(b).All(v => T("p", v) > 0))); Value("concat-all-log", TakeLog());
        Outcome("concat-first", () => Show(a.Concat(b).First())); Value("concat-first-log", TakeLog());
        Outcome("concat-first-pred", () => Show(a.Concat(b).First(v => T("p", v) > 3))); Value("concat-first-pred-log", TakeLog());
        Outcome("concat-firstordefault", () => Show(a.Concat(b).FirstOrDefault())); Value("concat-firstordefault-log", TakeLog());
        Outcome("concat-last", () => Show(a.Concat(b).Last())); Value("concat-last-log", TakeLog()); // fallback
        Outcome("concat-single-pred", () => Show(a.Concat(b).Single(v => T("p", v) > 0))); Value("concat-single-pred-log", TakeLog());
        Outcome("concat-elementat", () => Show(a.Concat(b).ElementAt(2))); Value("concat-elementat-log", TakeLog()); // fallback
        Outcome("concat-contains", () => Show(a.Concat(b).Contains(14))); Value("concat-contains-log", TakeLog());
        Outcome("concat-sum", () => Show(a.Concat(b).Sum())); Value("concat-sum-log", TakeLog());
        Outcome("concat-sum-selector", () => Show(a.Concat(b).Sum(v => T("sel", v)))); Value("concat-sum-selector-log", TakeLog());
        Outcome("concat-max", () => Show(a.Concat(b).Max())); Value("concat-max-log", TakeLog());
        Outcome("concat-min-selector", () => Show(a.Concat(b).Min(v => T("sel", v)))); Value("concat-min-selector-log", TakeLog());
        Outcome("concat-average-selector", () => Show(a.Concat(b).Average(v => T("sel", v)))); Value("concat-average-selector-log", TakeLog());
        Outcome("concat-aggregate", () => Show(a.Concat(b).Aggregate((s, v) => T("ag", s + v)))); Value("concat-aggregate-log", TakeLog());
        Outcome("concat-aggregate-seed", () => Show(a.Concat(b).Aggregate(0, (s, v) => T("ag", s + v)))); Value("concat-aggregate-seed-log", TakeLog());
        Outcome("concat-aggregate-result", () => Show(a.Concat(b).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("concat-aggregate-result-log", TakeLog());
        Outcome("concat-tohashset", () => Show(a.Concat(b).ToHashSet())); Value("concat-tohashset-log", TakeLog());
        Outcome("concat-todictionary", () => Show(a.Concat(b).ToDictionary(v => T("dk", v)))); Value("concat-todictionary-log", TakeLog()); // fallback
        Outcome("concat-toarray", () => Show(a.Concat(b).ToArray())); Value("concat-toarray-log", TakeLog());
        Outcome("concat-tolist", () => Show(a.Concat(b).ToList())); Value("concat-tolist-log", TakeLog());
        Outcome("concat-longcount-pred", () => Show(a.Concat(b).LongCount(v => T("p", v) > 2))); Value("concat-longcount-pred-log", TakeLog());
        Outcome("concat-firstordefault-pred", () => Show(a.Concat(b).FirstOrDefault(v => T("p", v) > 3))); Value("concat-firstordefault-pred-log", TakeLog());
        Outcome("concat-firstordefault-default", () => Show(a.Concat(b).FirstOrDefault(-1))); Value("concat-firstordefault-default-log", TakeLog());
        Outcome("concat-firstordefault-pred-default", () => Show(a.Concat(b).FirstOrDefault(v => T("p", v) > 100, -1))); Value("concat-firstordefault-pred-default-log", TakeLog());
        Outcome("concat-last-pred", () => Show(a.Concat(b).Last(v => T("p", v) > 3))); Value("concat-last-pred-log", TakeLog()); // fallback
        Outcome("concat-lastordefault", () => Show(a.Concat(b).LastOrDefault())); Value("concat-lastordefault-log", TakeLog()); // fallback
        Outcome("concat-lastordefault-pred-default", () => Show(a.Concat(b).LastOrDefault(v => T("p", v) > 100, -1))); Value("concat-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("concat-single", () => Show(a.Concat(b).Single())); Value("concat-single-log", TakeLog());
        Outcome("concat-singleordefault", () => Show(a.Concat(b).SingleOrDefault())); Value("concat-singleordefault-log", TakeLog());
        Outcome("concat-singleordefault-pred", () => Show(a.Concat(b).SingleOrDefault(v => T("p", v) == 14))); Value("concat-singleordefault-pred-log", TakeLog());
        Outcome("concat-singleordefault-default", () => Show(a.Concat(b).SingleOrDefault(-1))); Value("concat-singleordefault-default-log", TakeLog());
        Outcome("concat-singleordefault-pred-default", () => Show(a.Concat(b).SingleOrDefault(v => T("p", v) > 100, -1))); Value("concat-singleordefault-pred-default-log", TakeLog());
        Outcome("concat-elementatordefault", () => Show(a.Concat(b).ElementAtOrDefault(20))); Value("concat-elementatordefault-log", TakeLog()); // fallback
        Outcome("concat-max-selector", () => Show(a.Concat(b).Max(v => T("sel", v)))); Value("concat-max-selector-log", TakeLog());
        Outcome("concat-min", () => Show(a.Concat(b).Min())); Value("concat-min-log", TakeLog());
        Outcome("concat-average", () => Show(a.Concat(b).Average())); Value("concat-average-log", TakeLog());
        Outcome("concat-minby", () => Show(a.Concat(b).MinBy(v => T("mk", v % 3)))); Value("concat-minby-log", TakeLog());
        Outcome("concat-maxby", () => Show(a.Concat(b).MaxBy(v => T("mk", v % 3)))); Value("concat-maxby-log", TakeLog());
        Outcome("concat-todictionary-element", () => Show(a.Concat(b).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("concat-todictionary-element-log", TakeLog()); // fallback
        Outcome("concat-tohashset-comparer", () => Show(a.Concat(b).ToHashSet(tc))); Value("concat-tohashset-comparer-log", TakeLog());
        Outcome("concat-tohashset-comparer-default", () => Show(a.Concat(b).ToHashSet(EqualityComparer<int>.Default))); Value("concat-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("concat-contains-comparer", () => Show(a.Concat(b).Contains(14, tc))); Value("concat-contains-comparer-log", TakeLog());
        Outcome("concat-contains-comparer-default", () => Show(a.Concat(b).Contains(14, EqualityComparer<int>.Default))); Value("concat-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("concat-sequenceequal", () => Show(a.Concat(b).SequenceEqual(new[] { 4, 1, 3 }))); Value("concat-sequenceequal-log", TakeLog()); // fallback
    }
}
