#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Sources and simple stages, head append): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_append()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("append-count", () => Show(a.Append(5).Count())); Value("append-count-log", TakeLog()); // fallback
        Outcome("append-count-pred", () => Show(a.Append(5).Count(v => T("p", v) > 2))); Value("append-count-pred-log", TakeLog()); // fallback
        Outcome("append-longcount", () => Show(a.Append(5).LongCount())); Value("append-longcount-log", TakeLog()); // fallback
        Outcome("append-any", () => Show(a.Append(5).Any())); Value("append-any-log", TakeLog()); // fallback
        Outcome("append-any-pred", () => Show(a.Append(5).Any(v => T("p", v) > 3))); Value("append-any-pred-log", TakeLog()); // fallback
        Outcome("append-all", () => Show(a.Append(5).All(v => T("p", v) > 0))); Value("append-all-log", TakeLog()); // fallback
        Outcome("append-first", () => Show(a.Append(5).First())); Value("append-first-log", TakeLog()); // fallback
        Outcome("append-first-pred", () => Show(a.Append(5).First(v => T("p", v) > 3))); Value("append-first-pred-log", TakeLog()); // fallback
        Outcome("append-firstordefault", () => Show(a.Append(5).FirstOrDefault())); Value("append-firstordefault-log", TakeLog()); // fallback
        Outcome("append-last", () => Show(a.Append(5).Last())); Value("append-last-log", TakeLog()); // fallback
        Outcome("append-single-pred", () => Show(a.Append(5).Single(v => T("p", v) > 0))); Value("append-single-pred-log", TakeLog()); // fallback
        Outcome("append-elementat", () => Show(a.Append(5).ElementAt(2))); Value("append-elementat-log", TakeLog()); // fallback
        Outcome("append-contains", () => Show(a.Append(5).Contains(14))); Value("append-contains-log", TakeLog()); // fallback
        Outcome("append-sum", () => Show(a.Append(5).Sum())); Value("append-sum-log", TakeLog()); // fallback
        Outcome("append-sum-selector", () => Show(a.Append(5).Sum(v => T("sel", v)))); Value("append-sum-selector-log", TakeLog()); // fallback
        Outcome("append-max", () => Show(a.Append(5).Max())); Value("append-max-log", TakeLog()); // fallback
        Outcome("append-min-selector", () => Show(a.Append(5).Min(v => T("sel", v)))); Value("append-min-selector-log", TakeLog()); // fallback
        Outcome("append-average-selector", () => Show(a.Append(5).Average(v => T("sel", v)))); Value("append-average-selector-log", TakeLog()); // fallback
        Outcome("append-aggregate", () => Show(a.Append(5).Aggregate((s, v) => T("ag", s + v)))); Value("append-aggregate-log", TakeLog()); // fallback
        Outcome("append-aggregate-seed", () => Show(a.Append(5).Aggregate(0, (s, v) => T("ag", s + v)))); Value("append-aggregate-seed-log", TakeLog()); // fallback
        Outcome("append-aggregate-result", () => Show(a.Append(5).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("append-aggregate-result-log", TakeLog()); // fallback
        Outcome("append-tohashset", () => Show(a.Append(5).ToHashSet())); Value("append-tohashset-log", TakeLog()); // fallback
        Outcome("append-todictionary", () => Show(a.Append(5).ToDictionary(v => T("dk", v)))); Value("append-todictionary-log", TakeLog()); // fallback
        Outcome("append-toarray", () => Show(a.Append(5).ToArray())); Value("append-toarray-log", TakeLog());
        Outcome("append-tolist", () => Show(a.Append(5).ToList())); Value("append-tolist-log", TakeLog());
        Outcome("append-longcount-pred", () => Show(a.Append(5).LongCount(v => T("p", v) > 2))); Value("append-longcount-pred-log", TakeLog()); // fallback
        Outcome("append-firstordefault-pred", () => Show(a.Append(5).FirstOrDefault(v => T("p", v) > 3))); Value("append-firstordefault-pred-log", TakeLog()); // fallback
        Outcome("append-firstordefault-default", () => Show(a.Append(5).FirstOrDefault(-1))); Value("append-firstordefault-default-log", TakeLog()); // fallback
        Outcome("append-firstordefault-pred-default", () => Show(a.Append(5).FirstOrDefault(v => T("p", v) > 100, -1))); Value("append-firstordefault-pred-default-log", TakeLog()); // fallback
        Outcome("append-last-pred", () => Show(a.Append(5).Last(v => T("p", v) > 3))); Value("append-last-pred-log", TakeLog()); // fallback
        Outcome("append-lastordefault", () => Show(a.Append(5).LastOrDefault())); Value("append-lastordefault-log", TakeLog()); // fallback
        Outcome("append-lastordefault-pred-default", () => Show(a.Append(5).LastOrDefault(v => T("p", v) > 100, -1))); Value("append-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("append-single", () => Show(a.Append(5).Single())); Value("append-single-log", TakeLog()); // fallback
        Outcome("append-singleordefault", () => Show(a.Append(5).SingleOrDefault())); Value("append-singleordefault-log", TakeLog()); // fallback
        Outcome("append-singleordefault-pred", () => Show(a.Append(5).SingleOrDefault(v => T("p", v) == 14))); Value("append-singleordefault-pred-log", TakeLog()); // fallback
        Outcome("append-singleordefault-default", () => Show(a.Append(5).SingleOrDefault(-1))); Value("append-singleordefault-default-log", TakeLog()); // fallback
        Outcome("append-singleordefault-pred-default", () => Show(a.Append(5).SingleOrDefault(v => T("p", v) > 100, -1))); Value("append-singleordefault-pred-default-log", TakeLog()); // fallback
        Outcome("append-elementatordefault", () => Show(a.Append(5).ElementAtOrDefault(20))); Value("append-elementatordefault-log", TakeLog()); // fallback
        Outcome("append-max-selector", () => Show(a.Append(5).Max(v => T("sel", v)))); Value("append-max-selector-log", TakeLog()); // fallback
        Outcome("append-min", () => Show(a.Append(5).Min())); Value("append-min-log", TakeLog()); // fallback
        Outcome("append-average", () => Show(a.Append(5).Average())); Value("append-average-log", TakeLog()); // fallback
        Outcome("append-minby", () => Show(a.Append(5).MinBy(v => T("mk", v % 3)))); Value("append-minby-log", TakeLog()); // fallback
        Outcome("append-maxby", () => Show(a.Append(5).MaxBy(v => T("mk", v % 3)))); Value("append-maxby-log", TakeLog()); // fallback
        Outcome("append-todictionary-element", () => Show(a.Append(5).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("append-todictionary-element-log", TakeLog()); // fallback
        Outcome("append-tohashset-comparer", () => Show(a.Append(5).ToHashSet(tc))); Value("append-tohashset-comparer-log", TakeLog()); // fallback
        Outcome("append-tohashset-comparer-default", () => Show(a.Append(5).ToHashSet(EqualityComparer<int>.Default))); Value("append-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("append-contains-comparer", () => Show(a.Append(5).Contains(14, tc))); Value("append-contains-comparer-log", TakeLog()); // fallback
        Outcome("append-contains-comparer-default", () => Show(a.Append(5).Contains(14, EqualityComparer<int>.Default))); Value("append-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("append-sequenceequal", () => Show(a.Append(5).SequenceEqual(new[] { 4, 1, 3 }))); Value("append-sequenceequal-log", TakeLog()); // fallback
    }
}
