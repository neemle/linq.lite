#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Sources and simple stages, head where): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_where()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("where-count", () => Show(a.Where(x => T("w", x) % 2 == 0).Count())); Value("where-count-log", TakeLog());
        Outcome("where-count-pred", () => Show(a.Where(x => T("w", x) % 2 == 0).Count(v => T("p", v) > 2))); Value("where-count-pred-log", TakeLog());
        Outcome("where-longcount", () => Show(a.Where(x => T("w", x) % 2 == 0).LongCount())); Value("where-longcount-log", TakeLog());
        Outcome("where-any", () => Show(a.Where(x => T("w", x) % 2 == 0).Any())); Value("where-any-log", TakeLog());
        Outcome("where-any-pred", () => Show(a.Where(x => T("w", x) % 2 == 0).Any(v => T("p", v) > 3))); Value("where-any-pred-log", TakeLog());
        Outcome("where-all", () => Show(a.Where(x => T("w", x) % 2 == 0).All(v => T("p", v) > 0))); Value("where-all-log", TakeLog());
        Outcome("where-first", () => Show(a.Where(x => T("w", x) % 2 == 0).First())); Value("where-first-log", TakeLog());
        Outcome("where-first-pred", () => Show(a.Where(x => T("w", x) % 2 == 0).First(v => T("p", v) > 3))); Value("where-first-pred-log", TakeLog());
        Outcome("where-firstordefault", () => Show(a.Where(x => T("w", x) % 2 == 0).FirstOrDefault())); Value("where-firstordefault-log", TakeLog());
        Outcome("where-last", () => Show(a.Where(x => T("w", x) % 2 == 0).Last())); Value("where-last-log", TakeLog()); // fallback
        Outcome("where-single-pred", () => Show(a.Where(x => T("w", x) % 2 == 0).Single(v => T("p", v) > 0))); Value("where-single-pred-log", TakeLog());
        Outcome("where-elementat", () => Show(a.Where(x => T("w", x) % 2 == 0).ElementAt(2))); Value("where-elementat-log", TakeLog());
        Outcome("where-contains", () => Show(a.Where(x => T("w", x) % 2 == 0).Contains(14))); Value("where-contains-log", TakeLog());
        Outcome("where-sum", () => Show(a.Where(x => T("w", x) % 2 == 0).Sum())); Value("where-sum-log", TakeLog());
        Outcome("where-sum-selector", () => Show(a.Where(x => T("w", x) % 2 == 0).Sum(v => T("sel", v)))); Value("where-sum-selector-log", TakeLog());
        Outcome("where-max", () => Show(a.Where(x => T("w", x) % 2 == 0).Max())); Value("where-max-log", TakeLog());
        Outcome("where-min-selector", () => Show(a.Where(x => T("w", x) % 2 == 0).Min(v => T("sel", v)))); Value("where-min-selector-log", TakeLog());
        Outcome("where-average-selector", () => Show(a.Where(x => T("w", x) % 2 == 0).Average(v => T("sel", v)))); Value("where-average-selector-log", TakeLog());
        Outcome("where-aggregate", () => Show(a.Where(x => T("w", x) % 2 == 0).Aggregate((s, v) => T("ag", s + v)))); Value("where-aggregate-log", TakeLog());
        Outcome("where-aggregate-seed", () => Show(a.Where(x => T("w", x) % 2 == 0).Aggregate(0, (s, v) => T("ag", s + v)))); Value("where-aggregate-seed-log", TakeLog());
        Outcome("where-aggregate-result", () => Show(a.Where(x => T("w", x) % 2 == 0).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("where-aggregate-result-log", TakeLog());
        Outcome("where-tohashset", () => Show(a.Where(x => T("w", x) % 2 == 0).ToHashSet())); Value("where-tohashset-log", TakeLog());
        Outcome("where-todictionary", () => Show(a.Where(x => T("w", x) % 2 == 0).ToDictionary(v => T("dk", v)))); Value("where-todictionary-log", TakeLog());
        Outcome("where-toarray", () => Show(a.Where(x => T("w", x) % 2 == 0).ToArray())); Value("where-toarray-log", TakeLog());
        Outcome("where-tolist", () => Show(a.Where(x => T("w", x) % 2 == 0).ToList())); Value("where-tolist-log", TakeLog());
        Outcome("where-longcount-pred", () => Show(a.Where(x => T("w", x) % 2 == 0).LongCount(v => T("p", v) > 2))); Value("where-longcount-pred-log", TakeLog());
        Outcome("where-firstordefault-pred", () => Show(a.Where(x => T("w", x) % 2 == 0).FirstOrDefault(v => T("p", v) > 3))); Value("where-firstordefault-pred-log", TakeLog());
        Outcome("where-firstordefault-default", () => Show(a.Where(x => T("w", x) % 2 == 0).FirstOrDefault(-1))); Value("where-firstordefault-default-log", TakeLog());
        Outcome("where-firstordefault-pred-default", () => Show(a.Where(x => T("w", x) % 2 == 0).FirstOrDefault(v => T("p", v) > 100, -1))); Value("where-firstordefault-pred-default-log", TakeLog());
        Outcome("where-last-pred", () => Show(a.Where(x => T("w", x) % 2 == 0).Last(v => T("p", v) > 3))); Value("where-last-pred-log", TakeLog()); // fallback
        Outcome("where-lastordefault", () => Show(a.Where(x => T("w", x) % 2 == 0).LastOrDefault())); Value("where-lastordefault-log", TakeLog()); // fallback
        Outcome("where-lastordefault-pred-default", () => Show(a.Where(x => T("w", x) % 2 == 0).LastOrDefault(v => T("p", v) > 100, -1))); Value("where-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("where-single", () => Show(a.Where(x => T("w", x) % 2 == 0).Single())); Value("where-single-log", TakeLog());
        Outcome("where-singleordefault", () => Show(a.Where(x => T("w", x) % 2 == 0).SingleOrDefault())); Value("where-singleordefault-log", TakeLog());
        Outcome("where-singleordefault-pred", () => Show(a.Where(x => T("w", x) % 2 == 0).SingleOrDefault(v => T("p", v) == 14))); Value("where-singleordefault-pred-log", TakeLog());
        Outcome("where-singleordefault-default", () => Show(a.Where(x => T("w", x) % 2 == 0).SingleOrDefault(-1))); Value("where-singleordefault-default-log", TakeLog());
        Outcome("where-singleordefault-pred-default", () => Show(a.Where(x => T("w", x) % 2 == 0).SingleOrDefault(v => T("p", v) > 100, -1))); Value("where-singleordefault-pred-default-log", TakeLog());
        Outcome("where-elementatordefault", () => Show(a.Where(x => T("w", x) % 2 == 0).ElementAtOrDefault(20))); Value("where-elementatordefault-log", TakeLog());
        Outcome("where-max-selector", () => Show(a.Where(x => T("w", x) % 2 == 0).Max(v => T("sel", v)))); Value("where-max-selector-log", TakeLog());
        Outcome("where-min", () => Show(a.Where(x => T("w", x) % 2 == 0).Min())); Value("where-min-log", TakeLog());
        Outcome("where-average", () => Show(a.Where(x => T("w", x) % 2 == 0).Average())); Value("where-average-log", TakeLog());
        Outcome("where-minby", () => Show(a.Where(x => T("w", x) % 2 == 0).MinBy(v => T("mk", v % 3)))); Value("where-minby-log", TakeLog());
        Outcome("where-maxby", () => Show(a.Where(x => T("w", x) % 2 == 0).MaxBy(v => T("mk", v % 3)))); Value("where-maxby-log", TakeLog());
        Outcome("where-todictionary-element", () => Show(a.Where(x => T("w", x) % 2 == 0).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("where-todictionary-element-log", TakeLog());
        Outcome("where-tohashset-comparer", () => Show(a.Where(x => T("w", x) % 2 == 0).ToHashSet(tc))); Value("where-tohashset-comparer-log", TakeLog());
        Outcome("where-tohashset-comparer-default", () => Show(a.Where(x => T("w", x) % 2 == 0).ToHashSet(EqualityComparer<int>.Default))); Value("where-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("where-contains-comparer", () => Show(a.Where(x => T("w", x) % 2 == 0).Contains(14, tc))); Value("where-contains-comparer-log", TakeLog());
        Outcome("where-contains-comparer-default", () => Show(a.Where(x => T("w", x) % 2 == 0).Contains(14, EqualityComparer<int>.Default))); Value("where-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("where-sequenceequal", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(new[] { 4, 1, 3 }))); Value("where-sequenceequal-log", TakeLog()); // fallback
    }
}
