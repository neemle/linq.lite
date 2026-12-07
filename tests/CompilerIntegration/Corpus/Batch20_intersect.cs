#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head intersect): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_intersect()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("intersect-count", () => Show(a.Intersect(b).Count())); Value("intersect-count-log", TakeLog());
        Outcome("intersect-count-pred", () => Show(a.Intersect(b).Count(v => T("p", v) > 2))); Value("intersect-count-pred-log", TakeLog());
        Outcome("intersect-longcount", () => Show(a.Intersect(b).LongCount())); Value("intersect-longcount-log", TakeLog());
        Outcome("intersect-any", () => Show(a.Intersect(b).Any())); Value("intersect-any-log", TakeLog());
        Outcome("intersect-any-pred", () => Show(a.Intersect(b).Any(v => T("p", v) > 3))); Value("intersect-any-pred-log", TakeLog());
        Outcome("intersect-all", () => Show(a.Intersect(b).All(v => T("p", v) > 0))); Value("intersect-all-log", TakeLog());
        Outcome("intersect-first", () => Show(a.Intersect(b).First())); Value("intersect-first-log", TakeLog());
        Outcome("intersect-first-pred", () => Show(a.Intersect(b).First(v => T("p", v) > 3))); Value("intersect-first-pred-log", TakeLog());
        Outcome("intersect-firstordefault", () => Show(a.Intersect(b).FirstOrDefault())); Value("intersect-firstordefault-log", TakeLog());
        Outcome("intersect-last", () => Show(a.Intersect(b).Last())); Value("intersect-last-log", TakeLog());
        Outcome("intersect-single-pred", () => Show(a.Intersect(b).Single(v => T("p", v) > 0))); Value("intersect-single-pred-log", TakeLog());
        Outcome("intersect-elementat", () => Show(a.Intersect(b).ElementAt(2))); Value("intersect-elementat-log", TakeLog()); // fallback
        Outcome("intersect-contains", () => Show(a.Intersect(b).Contains(14))); Value("intersect-contains-log", TakeLog());
        Outcome("intersect-sum", () => Show(a.Intersect(b).Sum())); Value("intersect-sum-log", TakeLog());
        Outcome("intersect-sum-selector", () => Show(a.Intersect(b).Sum(v => T("sel", v)))); Value("intersect-sum-selector-log", TakeLog());
        Outcome("intersect-max", () => Show(a.Intersect(b).Max())); Value("intersect-max-log", TakeLog());
        Outcome("intersect-min-selector", () => Show(a.Intersect(b).Min(v => T("sel", v)))); Value("intersect-min-selector-log", TakeLog());
        Outcome("intersect-average-selector", () => Show(a.Intersect(b).Average(v => T("sel", v)))); Value("intersect-average-selector-log", TakeLog());
        Outcome("intersect-aggregate", () => Show(a.Intersect(b).Aggregate((s, v) => T("ag", s + v)))); Value("intersect-aggregate-log", TakeLog());
        Outcome("intersect-aggregate-seed", () => Show(a.Intersect(b).Aggregate(0, (s, v) => T("ag", s + v)))); Value("intersect-aggregate-seed-log", TakeLog());
        Outcome("intersect-aggregate-result", () => Show(a.Intersect(b).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("intersect-aggregate-result-log", TakeLog());
        Outcome("intersect-tohashset", () => Show(a.Intersect(b).ToHashSet())); Value("intersect-tohashset-log", TakeLog());
        Outcome("intersect-todictionary", () => Show(a.Intersect(b).ToDictionary(v => T("dk", v)))); Value("intersect-todictionary-log", TakeLog());
        Outcome("intersect-toarray", () => Show(a.Intersect(b).ToArray())); Value("intersect-toarray-log", TakeLog());
        Outcome("intersect-tolist", () => Show(a.Intersect(b).ToList())); Value("intersect-tolist-log", TakeLog());
        Outcome("intersect-longcount-pred", () => Show(a.Intersect(b).LongCount(v => T("p", v) > 2))); Value("intersect-longcount-pred-log", TakeLog());
        Outcome("intersect-firstordefault-pred", () => Show(a.Intersect(b).FirstOrDefault(v => T("p", v) > 3))); Value("intersect-firstordefault-pred-log", TakeLog());
        Outcome("intersect-firstordefault-default", () => Show(a.Intersect(b).FirstOrDefault(-1))); Value("intersect-firstordefault-default-log", TakeLog());
        Outcome("intersect-firstordefault-pred-default", () => Show(a.Intersect(b).FirstOrDefault(v => T("p", v) > 100, -1))); Value("intersect-firstordefault-pred-default-log", TakeLog());
        Outcome("intersect-last-pred", () => Show(a.Intersect(b).Last(v => T("p", v) > 3))); Value("intersect-last-pred-log", TakeLog());
        Outcome("intersect-lastordefault", () => Show(a.Intersect(b).LastOrDefault())); Value("intersect-lastordefault-log", TakeLog());
        Outcome("intersect-lastordefault-pred-default", () => Show(a.Intersect(b).LastOrDefault(v => T("p", v) > 100, -1))); Value("intersect-lastordefault-pred-default-log", TakeLog());
        Outcome("intersect-single", () => Show(a.Intersect(b).Single())); Value("intersect-single-log", TakeLog());
        Outcome("intersect-singleordefault", () => Show(a.Intersect(b).SingleOrDefault())); Value("intersect-singleordefault-log", TakeLog());
        Outcome("intersect-singleordefault-pred", () => Show(a.Intersect(b).SingleOrDefault(v => T("p", v) == 14))); Value("intersect-singleordefault-pred-log", TakeLog());
        Outcome("intersect-singleordefault-default", () => Show(a.Intersect(b).SingleOrDefault(-1))); Value("intersect-singleordefault-default-log", TakeLog());
        Outcome("intersect-singleordefault-pred-default", () => Show(a.Intersect(b).SingleOrDefault(v => T("p", v) > 100, -1))); Value("intersect-singleordefault-pred-default-log", TakeLog());
        Outcome("intersect-elementatordefault", () => Show(a.Intersect(b).ElementAtOrDefault(20))); Value("intersect-elementatordefault-log", TakeLog()); // fallback
        Outcome("intersect-max-selector", () => Show(a.Intersect(b).Max(v => T("sel", v)))); Value("intersect-max-selector-log", TakeLog());
        Outcome("intersect-min", () => Show(a.Intersect(b).Min())); Value("intersect-min-log", TakeLog());
        Outcome("intersect-average", () => Show(a.Intersect(b).Average())); Value("intersect-average-log", TakeLog());
        Outcome("intersect-minby", () => Show(a.Intersect(b).MinBy(v => T("mk", v % 3)))); Value("intersect-minby-log", TakeLog());
        Outcome("intersect-maxby", () => Show(a.Intersect(b).MaxBy(v => T("mk", v % 3)))); Value("intersect-maxby-log", TakeLog());
        Outcome("intersect-todictionary-element", () => Show(a.Intersect(b).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("intersect-todictionary-element-log", TakeLog());
        Outcome("intersect-tohashset-comparer", () => Show(a.Intersect(b).ToHashSet(tc))); Value("intersect-tohashset-comparer-log", TakeLog());
        Outcome("intersect-tohashset-comparer-default", () => Show(a.Intersect(b).ToHashSet(EqualityComparer<int>.Default))); Value("intersect-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("intersect-contains-comparer", () => Show(a.Intersect(b).Contains(14, tc))); Value("intersect-contains-comparer-log", TakeLog());
        Outcome("intersect-contains-comparer-default", () => Show(a.Intersect(b).Contains(14, EqualityComparer<int>.Default))); Value("intersect-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("intersect-sequenceequal", () => Show(a.Intersect(b).SequenceEqual(new[] { 4, 1, 3 }))); Value("intersect-sequenceequal-log", TakeLog()); // fallback
    }
}
