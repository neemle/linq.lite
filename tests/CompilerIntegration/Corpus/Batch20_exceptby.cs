#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head exceptby): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_exceptby()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("exceptby-count", () => Show(a.ExceptBy(b, x => T("ek", x)).Count())); Value("exceptby-count-log", TakeLog());
        Outcome("exceptby-count-pred", () => Show(a.ExceptBy(b, x => T("ek", x)).Count(v => T("p", v) > 2))); Value("exceptby-count-pred-log", TakeLog());
        Outcome("exceptby-longcount", () => Show(a.ExceptBy(b, x => T("ek", x)).LongCount())); Value("exceptby-longcount-log", TakeLog());
        Outcome("exceptby-any", () => Show(a.ExceptBy(b, x => T("ek", x)).Any())); Value("exceptby-any-log", TakeLog());
        Outcome("exceptby-any-pred", () => Show(a.ExceptBy(b, x => T("ek", x)).Any(v => T("p", v) > 3))); Value("exceptby-any-pred-log", TakeLog());
        Outcome("exceptby-all", () => Show(a.ExceptBy(b, x => T("ek", x)).All(v => T("p", v) > 0))); Value("exceptby-all-log", TakeLog());
        Outcome("exceptby-first", () => Show(a.ExceptBy(b, x => T("ek", x)).First())); Value("exceptby-first-log", TakeLog());
        Outcome("exceptby-first-pred", () => Show(a.ExceptBy(b, x => T("ek", x)).First(v => T("p", v) > 3))); Value("exceptby-first-pred-log", TakeLog());
        Outcome("exceptby-firstordefault", () => Show(a.ExceptBy(b, x => T("ek", x)).FirstOrDefault())); Value("exceptby-firstordefault-log", TakeLog());
        Outcome("exceptby-last", () => Show(a.ExceptBy(b, x => T("ek", x)).Last())); Value("exceptby-last-log", TakeLog());
        Outcome("exceptby-single-pred", () => Show(a.ExceptBy(b, x => T("ek", x)).Single(v => T("p", v) > 0))); Value("exceptby-single-pred-log", TakeLog());
        Outcome("exceptby-elementat", () => Show(a.ExceptBy(b, x => T("ek", x)).ElementAt(2))); Value("exceptby-elementat-log", TakeLog()); // fallback
        Outcome("exceptby-contains", () => Show(a.ExceptBy(b, x => T("ek", x)).Contains(14))); Value("exceptby-contains-log", TakeLog());
        Outcome("exceptby-sum", () => Show(a.ExceptBy(b, x => T("ek", x)).Sum())); Value("exceptby-sum-log", TakeLog());
        Outcome("exceptby-sum-selector", () => Show(a.ExceptBy(b, x => T("ek", x)).Sum(v => T("sel", v)))); Value("exceptby-sum-selector-log", TakeLog());
        Outcome("exceptby-max", () => Show(a.ExceptBy(b, x => T("ek", x)).Max())); Value("exceptby-max-log", TakeLog());
        Outcome("exceptby-min-selector", () => Show(a.ExceptBy(b, x => T("ek", x)).Min(v => T("sel", v)))); Value("exceptby-min-selector-log", TakeLog());
        Outcome("exceptby-average-selector", () => Show(a.ExceptBy(b, x => T("ek", x)).Average(v => T("sel", v)))); Value("exceptby-average-selector-log", TakeLog());
        Outcome("exceptby-aggregate", () => Show(a.ExceptBy(b, x => T("ek", x)).Aggregate((s, v) => T("ag", s + v)))); Value("exceptby-aggregate-log", TakeLog());
        Outcome("exceptby-aggregate-seed", () => Show(a.ExceptBy(b, x => T("ek", x)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("exceptby-aggregate-seed-log", TakeLog());
        Outcome("exceptby-aggregate-result", () => Show(a.ExceptBy(b, x => T("ek", x)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("exceptby-aggregate-result-log", TakeLog());
        Outcome("exceptby-tohashset", () => Show(a.ExceptBy(b, x => T("ek", x)).ToHashSet())); Value("exceptby-tohashset-log", TakeLog());
        Outcome("exceptby-todictionary", () => Show(a.ExceptBy(b, x => T("ek", x)).ToDictionary(v => T("dk", v)))); Value("exceptby-todictionary-log", TakeLog());
        Outcome("exceptby-toarray", () => Show(a.ExceptBy(b, x => T("ek", x)).ToArray())); Value("exceptby-toarray-log", TakeLog());
        Outcome("exceptby-tolist", () => Show(a.ExceptBy(b, x => T("ek", x)).ToList())); Value("exceptby-tolist-log", TakeLog());
        Outcome("exceptby-longcount-pred", () => Show(a.ExceptBy(b, x => T("ek", x)).LongCount(v => T("p", v) > 2))); Value("exceptby-longcount-pred-log", TakeLog());
        Outcome("exceptby-firstordefault-pred", () => Show(a.ExceptBy(b, x => T("ek", x)).FirstOrDefault(v => T("p", v) > 3))); Value("exceptby-firstordefault-pred-log", TakeLog());
        Outcome("exceptby-firstordefault-default", () => Show(a.ExceptBy(b, x => T("ek", x)).FirstOrDefault(-1))); Value("exceptby-firstordefault-default-log", TakeLog());
        Outcome("exceptby-firstordefault-pred-default", () => Show(a.ExceptBy(b, x => T("ek", x)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("exceptby-firstordefault-pred-default-log", TakeLog());
        Outcome("exceptby-last-pred", () => Show(a.ExceptBy(b, x => T("ek", x)).Last(v => T("p", v) > 3))); Value("exceptby-last-pred-log", TakeLog());
        Outcome("exceptby-lastordefault", () => Show(a.ExceptBy(b, x => T("ek", x)).LastOrDefault())); Value("exceptby-lastordefault-log", TakeLog());
        Outcome("exceptby-lastordefault-pred-default", () => Show(a.ExceptBy(b, x => T("ek", x)).LastOrDefault(v => T("p", v) > 100, -1))); Value("exceptby-lastordefault-pred-default-log", TakeLog());
        Outcome("exceptby-single", () => Show(a.ExceptBy(b, x => T("ek", x)).Single())); Value("exceptby-single-log", TakeLog());
        Outcome("exceptby-singleordefault", () => Show(a.ExceptBy(b, x => T("ek", x)).SingleOrDefault())); Value("exceptby-singleordefault-log", TakeLog());
        Outcome("exceptby-singleordefault-pred", () => Show(a.ExceptBy(b, x => T("ek", x)).SingleOrDefault(v => T("p", v) == 14))); Value("exceptby-singleordefault-pred-log", TakeLog());
        Outcome("exceptby-singleordefault-default", () => Show(a.ExceptBy(b, x => T("ek", x)).SingleOrDefault(-1))); Value("exceptby-singleordefault-default-log", TakeLog());
        Outcome("exceptby-singleordefault-pred-default", () => Show(a.ExceptBy(b, x => T("ek", x)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("exceptby-singleordefault-pred-default-log", TakeLog());
        Outcome("exceptby-elementatordefault", () => Show(a.ExceptBy(b, x => T("ek", x)).ElementAtOrDefault(20))); Value("exceptby-elementatordefault-log", TakeLog()); // fallback
        Outcome("exceptby-max-selector", () => Show(a.ExceptBy(b, x => T("ek", x)).Max(v => T("sel", v)))); Value("exceptby-max-selector-log", TakeLog());
        Outcome("exceptby-min", () => Show(a.ExceptBy(b, x => T("ek", x)).Min())); Value("exceptby-min-log", TakeLog());
        Outcome("exceptby-average", () => Show(a.ExceptBy(b, x => T("ek", x)).Average())); Value("exceptby-average-log", TakeLog());
        Outcome("exceptby-minby", () => Show(a.ExceptBy(b, x => T("ek", x)).MinBy(v => T("mk", v % 3)))); Value("exceptby-minby-log", TakeLog());
        Outcome("exceptby-maxby", () => Show(a.ExceptBy(b, x => T("ek", x)).MaxBy(v => T("mk", v % 3)))); Value("exceptby-maxby-log", TakeLog());
        Outcome("exceptby-todictionary-element", () => Show(a.ExceptBy(b, x => T("ek", x)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("exceptby-todictionary-element-log", TakeLog());
        Outcome("exceptby-tohashset-comparer", () => Show(a.ExceptBy(b, x => T("ek", x)).ToHashSet(tc))); Value("exceptby-tohashset-comparer-log", TakeLog());
        Outcome("exceptby-tohashset-comparer-default", () => Show(a.ExceptBy(b, x => T("ek", x)).ToHashSet(EqualityComparer<int>.Default))); Value("exceptby-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("exceptby-contains-comparer", () => Show(a.ExceptBy(b, x => T("ek", x)).Contains(14, tc))); Value("exceptby-contains-comparer-log", TakeLog());
        Outcome("exceptby-contains-comparer-default", () => Show(a.ExceptBy(b, x => T("ek", x)).Contains(14, EqualityComparer<int>.Default))); Value("exceptby-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("exceptby-sequenceequal", () => Show(a.ExceptBy(b, x => T("ek", x)).SequenceEqual(new[] { 4, 1, 3 }))); Value("exceptby-sequenceequal-log", TakeLog()); // fallback
    }
}
