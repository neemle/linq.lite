#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Sources and simple stages, head skiptake): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_skiptake()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("skiptake-count", () => Show(a.Skip(1).Take(4).Count())); Value("skiptake-count-log", TakeLog());
        Outcome("skiptake-count-pred", () => Show(a.Skip(1).Take(4).Count(v => T("p", v) > 2))); Value("skiptake-count-pred-log", TakeLog());
        Outcome("skiptake-longcount", () => Show(a.Skip(1).Take(4).LongCount())); Value("skiptake-longcount-log", TakeLog());
        Outcome("skiptake-any", () => Show(a.Skip(1).Take(4).Any())); Value("skiptake-any-log", TakeLog());
        Outcome("skiptake-any-pred", () => Show(a.Skip(1).Take(4).Any(v => T("p", v) > 3))); Value("skiptake-any-pred-log", TakeLog());
        Outcome("skiptake-all", () => Show(a.Skip(1).Take(4).All(v => T("p", v) > 0))); Value("skiptake-all-log", TakeLog());
        Outcome("skiptake-first", () => Show(a.Skip(1).Take(4).First())); Value("skiptake-first-log", TakeLog());
        Outcome("skiptake-first-pred", () => Show(a.Skip(1).Take(4).First(v => T("p", v) > 3))); Value("skiptake-first-pred-log", TakeLog());
        Outcome("skiptake-firstordefault", () => Show(a.Skip(1).Take(4).FirstOrDefault())); Value("skiptake-firstordefault-log", TakeLog());
        Outcome("skiptake-last", () => Show(a.Skip(1).Take(4).Last())); Value("skiptake-last-log", TakeLog()); // fallback
        Outcome("skiptake-single-pred", () => Show(a.Skip(1).Take(4).Single(v => T("p", v) > 0))); Value("skiptake-single-pred-log", TakeLog());
        Outcome("skiptake-elementat", () => Show(a.Skip(1).Take(4).ElementAt(2))); Value("skiptake-elementat-log", TakeLog()); // fallback
        Outcome("skiptake-contains", () => Show(a.Skip(1).Take(4).Contains(14))); Value("skiptake-contains-log", TakeLog());
        Outcome("skiptake-sum", () => Show(a.Skip(1).Take(4).Sum())); Value("skiptake-sum-log", TakeLog());
        Outcome("skiptake-sum-selector", () => Show(a.Skip(1).Take(4).Sum(v => T("sel", v)))); Value("skiptake-sum-selector-log", TakeLog());
        Outcome("skiptake-max", () => Show(a.Skip(1).Take(4).Max())); Value("skiptake-max-log", TakeLog());
        Outcome("skiptake-min-selector", () => Show(a.Skip(1).Take(4).Min(v => T("sel", v)))); Value("skiptake-min-selector-log", TakeLog());
        Outcome("skiptake-average-selector", () => Show(a.Skip(1).Take(4).Average(v => T("sel", v)))); Value("skiptake-average-selector-log", TakeLog());
        Outcome("skiptake-aggregate", () => Show(a.Skip(1).Take(4).Aggregate((s, v) => T("ag", s + v)))); Value("skiptake-aggregate-log", TakeLog());
        Outcome("skiptake-aggregate-seed", () => Show(a.Skip(1).Take(4).Aggregate(0, (s, v) => T("ag", s + v)))); Value("skiptake-aggregate-seed-log", TakeLog());
        Outcome("skiptake-aggregate-result", () => Show(a.Skip(1).Take(4).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("skiptake-aggregate-result-log", TakeLog());
        Outcome("skiptake-tohashset", () => Show(a.Skip(1).Take(4).ToHashSet())); Value("skiptake-tohashset-log", TakeLog());
        Outcome("skiptake-todictionary", () => Show(a.Skip(1).Take(4).ToDictionary(v => T("dk", v)))); Value("skiptake-todictionary-log", TakeLog()); // fallback
        Outcome("skiptake-toarray", () => Show(a.Skip(1).Take(4).ToArray())); Value("skiptake-toarray-log", TakeLog());
        Outcome("skiptake-tolist", () => Show(a.Skip(1).Take(4).ToList())); Value("skiptake-tolist-log", TakeLog());
        Outcome("skiptake-longcount-pred", () => Show(a.Skip(1).Take(4).LongCount(v => T("p", v) > 2))); Value("skiptake-longcount-pred-log", TakeLog());
        Outcome("skiptake-firstordefault-pred", () => Show(a.Skip(1).Take(4).FirstOrDefault(v => T("p", v) > 3))); Value("skiptake-firstordefault-pred-log", TakeLog());
        Outcome("skiptake-firstordefault-default", () => Show(a.Skip(1).Take(4).FirstOrDefault(-1))); Value("skiptake-firstordefault-default-log", TakeLog());
        Outcome("skiptake-firstordefault-pred-default", () => Show(a.Skip(1).Take(4).FirstOrDefault(v => T("p", v) > 100, -1))); Value("skiptake-firstordefault-pred-default-log", TakeLog());
        Outcome("skiptake-last-pred", () => Show(a.Skip(1).Take(4).Last(v => T("p", v) > 3))); Value("skiptake-last-pred-log", TakeLog()); // fallback
        Outcome("skiptake-lastordefault", () => Show(a.Skip(1).Take(4).LastOrDefault())); Value("skiptake-lastordefault-log", TakeLog()); // fallback
        Outcome("skiptake-lastordefault-pred-default", () => Show(a.Skip(1).Take(4).LastOrDefault(v => T("p", v) > 100, -1))); Value("skiptake-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("skiptake-single", () => Show(a.Skip(1).Take(4).Single())); Value("skiptake-single-log", TakeLog());
        Outcome("skiptake-singleordefault", () => Show(a.Skip(1).Take(4).SingleOrDefault())); Value("skiptake-singleordefault-log", TakeLog());
        Outcome("skiptake-singleordefault-pred", () => Show(a.Skip(1).Take(4).SingleOrDefault(v => T("p", v) == 14))); Value("skiptake-singleordefault-pred-log", TakeLog());
        Outcome("skiptake-singleordefault-default", () => Show(a.Skip(1).Take(4).SingleOrDefault(-1))); Value("skiptake-singleordefault-default-log", TakeLog());
        Outcome("skiptake-singleordefault-pred-default", () => Show(a.Skip(1).Take(4).SingleOrDefault(v => T("p", v) > 100, -1))); Value("skiptake-singleordefault-pred-default-log", TakeLog());
        Outcome("skiptake-elementatordefault", () => Show(a.Skip(1).Take(4).ElementAtOrDefault(20))); Value("skiptake-elementatordefault-log", TakeLog()); // fallback
        Outcome("skiptake-max-selector", () => Show(a.Skip(1).Take(4).Max(v => T("sel", v)))); Value("skiptake-max-selector-log", TakeLog());
        Outcome("skiptake-min", () => Show(a.Skip(1).Take(4).Min())); Value("skiptake-min-log", TakeLog());
        Outcome("skiptake-average", () => Show(a.Skip(1).Take(4).Average())); Value("skiptake-average-log", TakeLog());
        Outcome("skiptake-minby", () => Show(a.Skip(1).Take(4).MinBy(v => T("mk", v % 3)))); Value("skiptake-minby-log", TakeLog());
        Outcome("skiptake-maxby", () => Show(a.Skip(1).Take(4).MaxBy(v => T("mk", v % 3)))); Value("skiptake-maxby-log", TakeLog());
        Outcome("skiptake-todictionary-element", () => Show(a.Skip(1).Take(4).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("skiptake-todictionary-element-log", TakeLog()); // fallback
        Outcome("skiptake-tohashset-comparer", () => Show(a.Skip(1).Take(4).ToHashSet(tc))); Value("skiptake-tohashset-comparer-log", TakeLog());
        Outcome("skiptake-tohashset-comparer-default", () => Show(a.Skip(1).Take(4).ToHashSet(EqualityComparer<int>.Default))); Value("skiptake-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("skiptake-contains-comparer", () => Show(a.Skip(1).Take(4).Contains(14, tc))); Value("skiptake-contains-comparer-log", TakeLog());
        Outcome("skiptake-contains-comparer-default", () => Show(a.Skip(1).Take(4).Contains(14, EqualityComparer<int>.Default))); Value("skiptake-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("skiptake-sequenceequal", () => Show(a.Skip(1).Take(4).SequenceEqual(new[] { 4, 1, 3 }))); Value("skiptake-sequenceequal-log", TakeLog()); // fallback
    }
}
