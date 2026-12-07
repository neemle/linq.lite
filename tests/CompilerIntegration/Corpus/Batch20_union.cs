#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head union): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_union()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("union-count", () => Show(a.Union(b).Count())); Value("union-count-log", TakeLog()); // fallback
        Outcome("union-count-pred", () => Show(a.Union(b).Count(v => T("p", v) > 2))); Value("union-count-pred-log", TakeLog()); // fallback
        Outcome("union-longcount", () => Show(a.Union(b).LongCount())); Value("union-longcount-log", TakeLog()); // fallback
        Outcome("union-any", () => Show(a.Union(b).Any())); Value("union-any-log", TakeLog()); // fallback
        Outcome("union-any-pred", () => Show(a.Union(b).Any(v => T("p", v) > 3))); Value("union-any-pred-log", TakeLog()); // fallback
        Outcome("union-all", () => Show(a.Union(b).All(v => T("p", v) > 0))); Value("union-all-log", TakeLog()); // fallback
        Outcome("union-first", () => Show(a.Union(b).First())); Value("union-first-log", TakeLog()); // fallback
        Outcome("union-first-pred", () => Show(a.Union(b).First(v => T("p", v) > 3))); Value("union-first-pred-log", TakeLog()); // fallback
        Outcome("union-firstordefault", () => Show(a.Union(b).FirstOrDefault())); Value("union-firstordefault-log", TakeLog()); // fallback
        Outcome("union-last", () => Show(a.Union(b).Last())); Value("union-last-log", TakeLog()); // fallback
        Outcome("union-single-pred", () => Show(a.Union(b).Single(v => T("p", v) > 0))); Value("union-single-pred-log", TakeLog()); // fallback
        Outcome("union-elementat", () => Show(a.Union(b).ElementAt(2))); Value("union-elementat-log", TakeLog()); // fallback
        Outcome("union-contains", () => Show(a.Union(b).Contains(14))); Value("union-contains-log", TakeLog()); // fallback
        Outcome("union-sum", () => Show(a.Union(b).Sum())); Value("union-sum-log", TakeLog()); // fallback
        Outcome("union-sum-selector", () => Show(a.Union(b).Sum(v => T("sel", v)))); Value("union-sum-selector-log", TakeLog()); // fallback
        Outcome("union-max", () => Show(a.Union(b).Max())); Value("union-max-log", TakeLog()); // fallback
        Outcome("union-min-selector", () => Show(a.Union(b).Min(v => T("sel", v)))); Value("union-min-selector-log", TakeLog()); // fallback
        Outcome("union-average-selector", () => Show(a.Union(b).Average(v => T("sel", v)))); Value("union-average-selector-log", TakeLog()); // fallback
        Outcome("union-aggregate", () => Show(a.Union(b).Aggregate((s, v) => T("ag", s + v)))); Value("union-aggregate-log", TakeLog()); // fallback
        Outcome("union-aggregate-seed", () => Show(a.Union(b).Aggregate(0, (s, v) => T("ag", s + v)))); Value("union-aggregate-seed-log", TakeLog()); // fallback
        Outcome("union-aggregate-result", () => Show(a.Union(b).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("union-aggregate-result-log", TakeLog()); // fallback
        Outcome("union-tohashset", () => Show(a.Union(b).ToHashSet())); Value("union-tohashset-log", TakeLog()); // fallback
        Outcome("union-todictionary", () => Show(a.Union(b).ToDictionary(v => T("dk", v)))); Value("union-todictionary-log", TakeLog()); // fallback
        Outcome("union-toarray", () => Show(a.Union(b).ToArray())); Value("union-toarray-log", TakeLog());
        Outcome("union-tolist", () => Show(a.Union(b).ToList())); Value("union-tolist-log", TakeLog());
        Outcome("union-longcount-pred", () => Show(a.Union(b).LongCount(v => T("p", v) > 2))); Value("union-longcount-pred-log", TakeLog()); // fallback
        Outcome("union-firstordefault-pred", () => Show(a.Union(b).FirstOrDefault(v => T("p", v) > 3))); Value("union-firstordefault-pred-log", TakeLog()); // fallback
        Outcome("union-firstordefault-default", () => Show(a.Union(b).FirstOrDefault(-1))); Value("union-firstordefault-default-log", TakeLog()); // fallback
        Outcome("union-firstordefault-pred-default", () => Show(a.Union(b).FirstOrDefault(v => T("p", v) > 100, -1))); Value("union-firstordefault-pred-default-log", TakeLog()); // fallback
        Outcome("union-last-pred", () => Show(a.Union(b).Last(v => T("p", v) > 3))); Value("union-last-pred-log", TakeLog()); // fallback
        Outcome("union-lastordefault", () => Show(a.Union(b).LastOrDefault())); Value("union-lastordefault-log", TakeLog()); // fallback
        Outcome("union-lastordefault-pred-default", () => Show(a.Union(b).LastOrDefault(v => T("p", v) > 100, -1))); Value("union-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("union-single", () => Show(a.Union(b).Single())); Value("union-single-log", TakeLog()); // fallback
        Outcome("union-singleordefault", () => Show(a.Union(b).SingleOrDefault())); Value("union-singleordefault-log", TakeLog()); // fallback
        Outcome("union-singleordefault-pred", () => Show(a.Union(b).SingleOrDefault(v => T("p", v) == 14))); Value("union-singleordefault-pred-log", TakeLog()); // fallback
        Outcome("union-singleordefault-default", () => Show(a.Union(b).SingleOrDefault(-1))); Value("union-singleordefault-default-log", TakeLog()); // fallback
        Outcome("union-singleordefault-pred-default", () => Show(a.Union(b).SingleOrDefault(v => T("p", v) > 100, -1))); Value("union-singleordefault-pred-default-log", TakeLog()); // fallback
        Outcome("union-elementatordefault", () => Show(a.Union(b).ElementAtOrDefault(20))); Value("union-elementatordefault-log", TakeLog()); // fallback
        Outcome("union-max-selector", () => Show(a.Union(b).Max(v => T("sel", v)))); Value("union-max-selector-log", TakeLog()); // fallback
        Outcome("union-min", () => Show(a.Union(b).Min())); Value("union-min-log", TakeLog()); // fallback
        Outcome("union-average", () => Show(a.Union(b).Average())); Value("union-average-log", TakeLog()); // fallback
        Outcome("union-minby", () => Show(a.Union(b).MinBy(v => T("mk", v % 3)))); Value("union-minby-log", TakeLog()); // fallback
        Outcome("union-maxby", () => Show(a.Union(b).MaxBy(v => T("mk", v % 3)))); Value("union-maxby-log", TakeLog()); // fallback
        Outcome("union-todictionary-element", () => Show(a.Union(b).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("union-todictionary-element-log", TakeLog()); // fallback
        Outcome("union-tohashset-comparer", () => Show(a.Union(b).ToHashSet(tc))); Value("union-tohashset-comparer-log", TakeLog()); // fallback
        Outcome("union-tohashset-comparer-default", () => Show(a.Union(b).ToHashSet(EqualityComparer<int>.Default))); Value("union-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("union-contains-comparer", () => Show(a.Union(b).Contains(14, tc))); Value("union-contains-comparer-log", TakeLog()); // fallback
        Outcome("union-contains-comparer-default", () => Show(a.Union(b).Contains(14, EqualityComparer<int>.Default))); Value("union-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("union-sequenceequal", () => Show(a.Union(b).SequenceEqual(new[] { 4, 1, 3 }))); Value("union-sequenceequal-log", TakeLog()); // fallback
    }
}
