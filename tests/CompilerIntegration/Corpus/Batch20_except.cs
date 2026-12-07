#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head except): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_except()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("except-count", () => Show(a.Except(b).Count())); Value("except-count-log", TakeLog());
        Outcome("except-count-pred", () => Show(a.Except(b).Count(v => T("p", v) > 2))); Value("except-count-pred-log", TakeLog());
        Outcome("except-longcount", () => Show(a.Except(b).LongCount())); Value("except-longcount-log", TakeLog());
        Outcome("except-any", () => Show(a.Except(b).Any())); Value("except-any-log", TakeLog());
        Outcome("except-any-pred", () => Show(a.Except(b).Any(v => T("p", v) > 3))); Value("except-any-pred-log", TakeLog());
        Outcome("except-all", () => Show(a.Except(b).All(v => T("p", v) > 0))); Value("except-all-log", TakeLog());
        Outcome("except-first", () => Show(a.Except(b).First())); Value("except-first-log", TakeLog());
        Outcome("except-first-pred", () => Show(a.Except(b).First(v => T("p", v) > 3))); Value("except-first-pred-log", TakeLog());
        Outcome("except-firstordefault", () => Show(a.Except(b).FirstOrDefault())); Value("except-firstordefault-log", TakeLog());
        Outcome("except-last", () => Show(a.Except(b).Last())); Value("except-last-log", TakeLog());
        Outcome("except-single-pred", () => Show(a.Except(b).Single(v => T("p", v) > 0))); Value("except-single-pred-log", TakeLog());
        Outcome("except-elementat", () => Show(a.Except(b).ElementAt(2))); Value("except-elementat-log", TakeLog()); // fallback
        Outcome("except-contains", () => Show(a.Except(b).Contains(14))); Value("except-contains-log", TakeLog());
        Outcome("except-sum", () => Show(a.Except(b).Sum())); Value("except-sum-log", TakeLog());
        Outcome("except-sum-selector", () => Show(a.Except(b).Sum(v => T("sel", v)))); Value("except-sum-selector-log", TakeLog());
        Outcome("except-max", () => Show(a.Except(b).Max())); Value("except-max-log", TakeLog());
        Outcome("except-min-selector", () => Show(a.Except(b).Min(v => T("sel", v)))); Value("except-min-selector-log", TakeLog());
        Outcome("except-average-selector", () => Show(a.Except(b).Average(v => T("sel", v)))); Value("except-average-selector-log", TakeLog());
        Outcome("except-aggregate", () => Show(a.Except(b).Aggregate((s, v) => T("ag", s + v)))); Value("except-aggregate-log", TakeLog());
        Outcome("except-aggregate-seed", () => Show(a.Except(b).Aggregate(0, (s, v) => T("ag", s + v)))); Value("except-aggregate-seed-log", TakeLog());
        Outcome("except-aggregate-result", () => Show(a.Except(b).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("except-aggregate-result-log", TakeLog());
        Outcome("except-tohashset", () => Show(a.Except(b).ToHashSet())); Value("except-tohashset-log", TakeLog());
        Outcome("except-todictionary", () => Show(a.Except(b).ToDictionary(v => T("dk", v)))); Value("except-todictionary-log", TakeLog());
        Outcome("except-toarray", () => Show(a.Except(b).ToArray())); Value("except-toarray-log", TakeLog());
        Outcome("except-tolist", () => Show(a.Except(b).ToList())); Value("except-tolist-log", TakeLog());
        Outcome("except-longcount-pred", () => Show(a.Except(b).LongCount(v => T("p", v) > 2))); Value("except-longcount-pred-log", TakeLog());
        Outcome("except-firstordefault-pred", () => Show(a.Except(b).FirstOrDefault(v => T("p", v) > 3))); Value("except-firstordefault-pred-log", TakeLog());
        Outcome("except-firstordefault-default", () => Show(a.Except(b).FirstOrDefault(-1))); Value("except-firstordefault-default-log", TakeLog());
        Outcome("except-firstordefault-pred-default", () => Show(a.Except(b).FirstOrDefault(v => T("p", v) > 100, -1))); Value("except-firstordefault-pred-default-log", TakeLog());
        Outcome("except-last-pred", () => Show(a.Except(b).Last(v => T("p", v) > 3))); Value("except-last-pred-log", TakeLog());
        Outcome("except-lastordefault", () => Show(a.Except(b).LastOrDefault())); Value("except-lastordefault-log", TakeLog());
        Outcome("except-lastordefault-pred-default", () => Show(a.Except(b).LastOrDefault(v => T("p", v) > 100, -1))); Value("except-lastordefault-pred-default-log", TakeLog());
        Outcome("except-single", () => Show(a.Except(b).Single())); Value("except-single-log", TakeLog());
        Outcome("except-singleordefault", () => Show(a.Except(b).SingleOrDefault())); Value("except-singleordefault-log", TakeLog());
        Outcome("except-singleordefault-pred", () => Show(a.Except(b).SingleOrDefault(v => T("p", v) == 14))); Value("except-singleordefault-pred-log", TakeLog());
        Outcome("except-singleordefault-default", () => Show(a.Except(b).SingleOrDefault(-1))); Value("except-singleordefault-default-log", TakeLog());
        Outcome("except-singleordefault-pred-default", () => Show(a.Except(b).SingleOrDefault(v => T("p", v) > 100, -1))); Value("except-singleordefault-pred-default-log", TakeLog());
        Outcome("except-elementatordefault", () => Show(a.Except(b).ElementAtOrDefault(20))); Value("except-elementatordefault-log", TakeLog()); // fallback
        Outcome("except-max-selector", () => Show(a.Except(b).Max(v => T("sel", v)))); Value("except-max-selector-log", TakeLog());
        Outcome("except-min", () => Show(a.Except(b).Min())); Value("except-min-log", TakeLog());
        Outcome("except-average", () => Show(a.Except(b).Average())); Value("except-average-log", TakeLog());
        Outcome("except-minby", () => Show(a.Except(b).MinBy(v => T("mk", v % 3)))); Value("except-minby-log", TakeLog());
        Outcome("except-maxby", () => Show(a.Except(b).MaxBy(v => T("mk", v % 3)))); Value("except-maxby-log", TakeLog());
        Outcome("except-todictionary-element", () => Show(a.Except(b).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("except-todictionary-element-log", TakeLog());
        Outcome("except-tohashset-comparer", () => Show(a.Except(b).ToHashSet(tc))); Value("except-tohashset-comparer-log", TakeLog());
        Outcome("except-tohashset-comparer-default", () => Show(a.Except(b).ToHashSet(EqualityComparer<int>.Default))); Value("except-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("except-contains-comparer", () => Show(a.Except(b).Contains(14, tc))); Value("except-contains-comparer-log", TakeLog());
        Outcome("except-contains-comparer-default", () => Show(a.Except(b).Contains(14, EqualityComparer<int>.Default))); Value("except-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("except-sequenceequal", () => Show(a.Except(b).SequenceEqual(new[] { 4, 1, 3 }))); Value("except-sequenceequal-log", TakeLog()); // fallback
    }
}
