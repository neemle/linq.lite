#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head order): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_order()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("order-count", () => Show(a.Order().Count())); Value("order-count-log", TakeLog());
        Outcome("order-count-pred", () => Show(a.Order().Count(v => T("p", v) > 2))); Value("order-count-pred-log", TakeLog());
        Outcome("order-longcount", () => Show(a.Order().LongCount())); Value("order-longcount-log", TakeLog()); // fallback
        Outcome("order-any", () => Show(a.Order().Any())); Value("order-any-log", TakeLog());
        Outcome("order-any-pred", () => Show(a.Order().Any(v => T("p", v) > 3))); Value("order-any-pred-log", TakeLog());
        Outcome("order-all", () => Show(a.Order().All(v => T("p", v) > 0))); Value("order-all-log", TakeLog());
        Outcome("order-first", () => Show(a.Order().First())); Value("order-first-log", TakeLog());
        Outcome("order-first-pred", () => Show(a.Order().First(v => T("p", v) > 3))); Value("order-first-pred-log", TakeLog());
        Outcome("order-firstordefault", () => Show(a.Order().FirstOrDefault())); Value("order-firstordefault-log", TakeLog());
        Outcome("order-last", () => Show(a.Order().Last())); Value("order-last-log", TakeLog());
        Outcome("order-single-pred", () => Show(a.Order().Single(v => T("p", v) > 0))); Value("order-single-pred-log", TakeLog());
        Outcome("order-elementat", () => Show(a.Order().ElementAt(2))); Value("order-elementat-log", TakeLog()); // fallback
        Outcome("order-contains", () => Show(a.Order().Contains(14))); Value("order-contains-log", TakeLog()); // fallback
        Outcome("order-sum", () => Show(a.Order().Sum())); Value("order-sum-log", TakeLog());
        Outcome("order-sum-selector", () => Show(a.Order().Sum(v => T("sel", v)))); Value("order-sum-selector-log", TakeLog());
        Outcome("order-max", () => Show(a.Order().Max())); Value("order-max-log", TakeLog());
        Outcome("order-min-selector", () => Show(a.Order().Min(v => T("sel", v)))); Value("order-min-selector-log", TakeLog());
        Outcome("order-average-selector", () => Show(a.Order().Average(v => T("sel", v)))); Value("order-average-selector-log", TakeLog());
        Outcome("order-aggregate", () => Show(a.Order().Aggregate((s, v) => T("ag", s + v)))); Value("order-aggregate-log", TakeLog());
        Outcome("order-aggregate-seed", () => Show(a.Order().Aggregate(0, (s, v) => T("ag", s + v)))); Value("order-aggregate-seed-log", TakeLog());
        Outcome("order-aggregate-result", () => Show(a.Order().Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("order-aggregate-result-log", TakeLog());
        Outcome("order-tohashset", () => Show(a.Order().ToHashSet())); Value("order-tohashset-log", TakeLog());
        Outcome("order-todictionary", () => Show(a.Order().ToDictionary(v => T("dk", v)))); Value("order-todictionary-log", TakeLog()); // fallback
        Outcome("order-toarray", () => Show(a.Order().ToArray())); Value("order-toarray-log", TakeLog());
        Outcome("order-tolist", () => Show(a.Order().ToList())); Value("order-tolist-log", TakeLog());
        Outcome("order-longcount-pred", () => Show(a.Order().LongCount(v => T("p", v) > 2))); Value("order-longcount-pred-log", TakeLog());
        Outcome("order-firstordefault-pred", () => Show(a.Order().FirstOrDefault(v => T("p", v) > 3))); Value("order-firstordefault-pred-log", TakeLog());
        Outcome("order-firstordefault-default", () => Show(a.Order().FirstOrDefault(-1))); Value("order-firstordefault-default-log", TakeLog()); // fallback
        Outcome("order-firstordefault-pred-default", () => Show(a.Order().FirstOrDefault(v => T("p", v) > 100, -1))); Value("order-firstordefault-pred-default-log", TakeLog()); // fallback
        Outcome("order-last-pred", () => Show(a.Order().Last(v => T("p", v) > 3))); Value("order-last-pred-log", TakeLog()); // fallback
        Outcome("order-lastordefault", () => Show(a.Order().LastOrDefault())); Value("order-lastordefault-log", TakeLog());
        Outcome("order-lastordefault-pred-default", () => Show(a.Order().LastOrDefault(v => T("p", v) > 100, -1))); Value("order-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("order-single", () => Show(a.Order().Single())); Value("order-single-log", TakeLog()); // fallback
        Outcome("order-singleordefault", () => Show(a.Order().SingleOrDefault())); Value("order-singleordefault-log", TakeLog()); // fallback
        Outcome("order-singleordefault-pred", () => Show(a.Order().SingleOrDefault(v => T("p", v) == 14))); Value("order-singleordefault-pred-log", TakeLog());
        Outcome("order-singleordefault-default", () => Show(a.Order().SingleOrDefault(-1))); Value("order-singleordefault-default-log", TakeLog()); // fallback
        Outcome("order-singleordefault-pred-default", () => Show(a.Order().SingleOrDefault(v => T("p", v) > 100, -1))); Value("order-singleordefault-pred-default-log", TakeLog()); // fallback
        Outcome("order-elementatordefault", () => Show(a.Order().ElementAtOrDefault(20))); Value("order-elementatordefault-log", TakeLog()); // fallback
        Outcome("order-max-selector", () => Show(a.Order().Max(v => T("sel", v)))); Value("order-max-selector-log", TakeLog());
        Outcome("order-min", () => Show(a.Order().Min())); Value("order-min-log", TakeLog());
        Outcome("order-average", () => Show(a.Order().Average())); Value("order-average-log", TakeLog());
        Outcome("order-minby", () => Show(a.Order().MinBy(v => T("mk", v % 3)))); Value("order-minby-log", TakeLog()); // fallback
        Outcome("order-maxby", () => Show(a.Order().MaxBy(v => T("mk", v % 3)))); Value("order-maxby-log", TakeLog()); // fallback
        Outcome("order-todictionary-element", () => Show(a.Order().ToDictionary(v => T("dk", v), v => T("de", v)))); Value("order-todictionary-element-log", TakeLog()); // fallback
        Outcome("order-tohashset-comparer", () => Show(a.Order().ToHashSet(tc))); Value("order-tohashset-comparer-log", TakeLog());
        Outcome("order-tohashset-comparer-default", () => Show(a.Order().ToHashSet(EqualityComparer<int>.Default))); Value("order-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("order-contains-comparer", () => Show(a.Order().Contains(14, tc))); Value("order-contains-comparer-log", TakeLog()); // fallback
        Outcome("order-contains-comparer-default", () => Show(a.Order().Contains(14, EqualityComparer<int>.Default))); Value("order-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("order-sequenceequal", () => Show(a.Order().SequenceEqual(new[] { 4, 1, 3 }))); Value("order-sequenceequal-log", TakeLog()); // fallback
    }
}
