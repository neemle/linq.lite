#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head orderby-where): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_orderby_where()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("orderby-where-count", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Count())); Value("orderby-where-count-log", TakeLog());
        Outcome("orderby-where-count-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Count(v => T("p", v) > 2))); Value("orderby-where-count-pred-log", TakeLog());
        Outcome("orderby-where-longcount", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).LongCount())); Value("orderby-where-longcount-log", TakeLog());
        Outcome("orderby-where-any", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Any())); Value("orderby-where-any-log", TakeLog());
        Outcome("orderby-where-any-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Any(v => T("p", v) > 3))); Value("orderby-where-any-pred-log", TakeLog());
        Outcome("orderby-where-all", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).All(v => T("p", v) > 0))); Value("orderby-where-all-log", TakeLog());
        Outcome("orderby-where-first", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).First())); Value("orderby-where-first-log", TakeLog()); // fallback
        Outcome("orderby-where-first-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).First(v => T("p", v) > 3))); Value("orderby-where-first-pred-log", TakeLog());
        Outcome("orderby-where-firstordefault", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).FirstOrDefault())); Value("orderby-where-firstordefault-log", TakeLog()); // fallback
        Outcome("orderby-where-last", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Last())); Value("orderby-where-last-log", TakeLog()); // fallback
        Outcome("orderby-where-single-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Single(v => T("p", v) > 0))); Value("orderby-where-single-pred-log", TakeLog());
        Outcome("orderby-where-elementat", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ElementAt(2))); Value("orderby-where-elementat-log", TakeLog()); // fallback
        Outcome("orderby-where-contains", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Contains(14))); Value("orderby-where-contains-log", TakeLog()); // fallback
        Outcome("orderby-where-sum", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Sum())); Value("orderby-where-sum-log", TakeLog());
        Outcome("orderby-where-sum-selector", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Sum(v => T("sel", v)))); Value("orderby-where-sum-selector-log", TakeLog());
        Outcome("orderby-where-max", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Max())); Value("orderby-where-max-log", TakeLog());
        Outcome("orderby-where-min-selector", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Min(v => T("sel", v)))); Value("orderby-where-min-selector-log", TakeLog());
        Outcome("orderby-where-average-selector", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Average(v => T("sel", v)))); Value("orderby-where-average-selector-log", TakeLog());
        Outcome("orderby-where-aggregate", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Aggregate((s, v) => T("ag", s + v)))); Value("orderby-where-aggregate-log", TakeLog());
        Outcome("orderby-where-aggregate-seed", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Aggregate(0, (s, v) => T("ag", s + v)))); Value("orderby-where-aggregate-seed-log", TakeLog());
        Outcome("orderby-where-aggregate-result", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("orderby-where-aggregate-result-log", TakeLog());
        Outcome("orderby-where-tohashset", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ToHashSet())); Value("orderby-where-tohashset-log", TakeLog());
        Outcome("orderby-where-todictionary", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ToDictionary(v => T("dk", v)))); Value("orderby-where-todictionary-log", TakeLog()); // fallback
        Outcome("orderby-where-toarray", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ToArray())); Value("orderby-where-toarray-log", TakeLog());
        Outcome("orderby-where-tolist", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ToList())); Value("orderby-where-tolist-log", TakeLog());
        Outcome("orderby-where-longcount-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).LongCount(v => T("p", v) > 2))); Value("orderby-where-longcount-pred-log", TakeLog());
        Outcome("orderby-where-firstordefault-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).FirstOrDefault(v => T("p", v) > 3))); Value("orderby-where-firstordefault-pred-log", TakeLog());
        Outcome("orderby-where-firstordefault-default", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).FirstOrDefault(-1))); Value("orderby-where-firstordefault-default-log", TakeLog()); // fallback
        Outcome("orderby-where-firstordefault-pred-default", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).FirstOrDefault(v => T("p", v) > 100, -1))); Value("orderby-where-firstordefault-pred-default-log", TakeLog()); // fallback
        Outcome("orderby-where-last-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Last(v => T("p", v) > 3))); Value("orderby-where-last-pred-log", TakeLog()); // fallback
        Outcome("orderby-where-lastordefault", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).LastOrDefault())); Value("orderby-where-lastordefault-log", TakeLog()); // fallback
        Outcome("orderby-where-lastordefault-pred-default", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).LastOrDefault(v => T("p", v) > 100, -1))); Value("orderby-where-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("orderby-where-single", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Single())); Value("orderby-where-single-log", TakeLog()); // fallback
        Outcome("orderby-where-singleordefault", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).SingleOrDefault())); Value("orderby-where-singleordefault-log", TakeLog()); // fallback
        Outcome("orderby-where-singleordefault-pred", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).SingleOrDefault(v => T("p", v) == 14))); Value("orderby-where-singleordefault-pred-log", TakeLog());
        Outcome("orderby-where-singleordefault-default", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).SingleOrDefault(-1))); Value("orderby-where-singleordefault-default-log", TakeLog()); // fallback
        Outcome("orderby-where-singleordefault-pred-default", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).SingleOrDefault(v => T("p", v) > 100, -1))); Value("orderby-where-singleordefault-pred-default-log", TakeLog()); // fallback
        Outcome("orderby-where-elementatordefault", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ElementAtOrDefault(20))); Value("orderby-where-elementatordefault-log", TakeLog()); // fallback
        Outcome("orderby-where-max-selector", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Max(v => T("sel", v)))); Value("orderby-where-max-selector-log", TakeLog());
        Outcome("orderby-where-min", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Min())); Value("orderby-where-min-log", TakeLog());
        Outcome("orderby-where-average", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Average())); Value("orderby-where-average-log", TakeLog());
        Outcome("orderby-where-minby", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).MinBy(v => T("mk", v % 3)))); Value("orderby-where-minby-log", TakeLog()); // fallback
        Outcome("orderby-where-maxby", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).MaxBy(v => T("mk", v % 3)))); Value("orderby-where-maxby-log", TakeLog()); // fallback
        Outcome("orderby-where-todictionary-element", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("orderby-where-todictionary-element-log", TakeLog()); // fallback
        Outcome("orderby-where-tohashset-comparer", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ToHashSet(tc))); Value("orderby-where-tohashset-comparer-log", TakeLog());
        Outcome("orderby-where-tohashset-comparer-default", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).ToHashSet(EqualityComparer<int>.Default))); Value("orderby-where-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("orderby-where-contains-comparer", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Contains(14, tc))); Value("orderby-where-contains-comparer-log", TakeLog()); // fallback
        Outcome("orderby-where-contains-comparer-default", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).Contains(14, EqualityComparer<int>.Default))); Value("orderby-where-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("orderby-where-sequenceequal", () => Show(a.OrderBy(x => T("ok", x)).Where(v => T("w", v) > 1).SequenceEqual(new[] { 4, 1, 3 }))); Value("orderby-where-sequenceequal-log", TakeLog()); // fallback
    }
}
