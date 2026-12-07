#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head distinctby): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_distinctby()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("distinctby-count", () => Show(a.DistinctBy(x => T("dk", x % 4)).Count())); Value("distinctby-count-log", TakeLog());
        Outcome("distinctby-count-pred", () => Show(a.DistinctBy(x => T("dk", x % 4)).Count(v => T("p", v) > 2))); Value("distinctby-count-pred-log", TakeLog());
        Outcome("distinctby-longcount", () => Show(a.DistinctBy(x => T("dk", x % 4)).LongCount())); Value("distinctby-longcount-log", TakeLog());
        Outcome("distinctby-any", () => Show(a.DistinctBy(x => T("dk", x % 4)).Any())); Value("distinctby-any-log", TakeLog());
        Outcome("distinctby-any-pred", () => Show(a.DistinctBy(x => T("dk", x % 4)).Any(v => T("p", v) > 3))); Value("distinctby-any-pred-log", TakeLog());
        Outcome("distinctby-all", () => Show(a.DistinctBy(x => T("dk", x % 4)).All(v => T("p", v) > 0))); Value("distinctby-all-log", TakeLog());
        Outcome("distinctby-first", () => Show(a.DistinctBy(x => T("dk", x % 4)).First())); Value("distinctby-first-log", TakeLog());
        Outcome("distinctby-first-pred", () => Show(a.DistinctBy(x => T("dk", x % 4)).First(v => T("p", v) > 3))); Value("distinctby-first-pred-log", TakeLog());
        Outcome("distinctby-firstordefault", () => Show(a.DistinctBy(x => T("dk", x % 4)).FirstOrDefault())); Value("distinctby-firstordefault-log", TakeLog());
        Outcome("distinctby-last", () => Show(a.DistinctBy(x => T("dk", x % 4)).Last())); Value("distinctby-last-log", TakeLog());
        Outcome("distinctby-single-pred", () => Show(a.DistinctBy(x => T("dk", x % 4)).Single(v => T("p", v) > 0))); Value("distinctby-single-pred-log", TakeLog());
        Outcome("distinctby-elementat", () => Show(a.DistinctBy(x => T("dk", x % 4)).ElementAt(2))); Value("distinctby-elementat-log", TakeLog());
        Outcome("distinctby-contains", () => Show(a.DistinctBy(x => T("dk", x % 4)).Contains(14))); Value("distinctby-contains-log", TakeLog());
        Outcome("distinctby-sum", () => Show(a.DistinctBy(x => T("dk", x % 4)).Sum())); Value("distinctby-sum-log", TakeLog());
        Outcome("distinctby-sum-selector", () => Show(a.DistinctBy(x => T("dk", x % 4)).Sum(v => T("sel", v)))); Value("distinctby-sum-selector-log", TakeLog());
        Outcome("distinctby-max", () => Show(a.DistinctBy(x => T("dk", x % 4)).Max())); Value("distinctby-max-log", TakeLog());
        Outcome("distinctby-min-selector", () => Show(a.DistinctBy(x => T("dk", x % 4)).Min(v => T("sel", v)))); Value("distinctby-min-selector-log", TakeLog());
        Outcome("distinctby-average-selector", () => Show(a.DistinctBy(x => T("dk", x % 4)).Average(v => T("sel", v)))); Value("distinctby-average-selector-log", TakeLog());
        Outcome("distinctby-aggregate", () => Show(a.DistinctBy(x => T("dk", x % 4)).Aggregate((s, v) => T("ag", s + v)))); Value("distinctby-aggregate-log", TakeLog());
        Outcome("distinctby-aggregate-seed", () => Show(a.DistinctBy(x => T("dk", x % 4)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("distinctby-aggregate-seed-log", TakeLog());
        Outcome("distinctby-aggregate-result", () => Show(a.DistinctBy(x => T("dk", x % 4)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("distinctby-aggregate-result-log", TakeLog());
        Outcome("distinctby-tohashset", () => Show(a.DistinctBy(x => T("dk", x % 4)).ToHashSet())); Value("distinctby-tohashset-log", TakeLog());
        Outcome("distinctby-todictionary", () => Show(a.DistinctBy(x => T("dk", x % 4)).ToDictionary(v => T("dk", v)))); Value("distinctby-todictionary-log", TakeLog());
        Outcome("distinctby-toarray", () => Show(a.DistinctBy(x => T("dk", x % 4)).ToArray())); Value("distinctby-toarray-log", TakeLog());
        Outcome("distinctby-tolist", () => Show(a.DistinctBy(x => T("dk", x % 4)).ToList())); Value("distinctby-tolist-log", TakeLog());
        Outcome("distinctby-longcount-pred", () => Show(a.DistinctBy(x => T("dk", x % 4)).LongCount(v => T("p", v) > 2))); Value("distinctby-longcount-pred-log", TakeLog());
        Outcome("distinctby-firstordefault-pred", () => Show(a.DistinctBy(x => T("dk", x % 4)).FirstOrDefault(v => T("p", v) > 3))); Value("distinctby-firstordefault-pred-log", TakeLog());
        Outcome("distinctby-firstordefault-default", () => Show(a.DistinctBy(x => T("dk", x % 4)).FirstOrDefault(-1))); Value("distinctby-firstordefault-default-log", TakeLog());
        Outcome("distinctby-firstordefault-pred-default", () => Show(a.DistinctBy(x => T("dk", x % 4)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("distinctby-firstordefault-pred-default-log", TakeLog());
        Outcome("distinctby-last-pred", () => Show(a.DistinctBy(x => T("dk", x % 4)).Last(v => T("p", v) > 3))); Value("distinctby-last-pred-log", TakeLog());
        Outcome("distinctby-lastordefault", () => Show(a.DistinctBy(x => T("dk", x % 4)).LastOrDefault())); Value("distinctby-lastordefault-log", TakeLog());
        Outcome("distinctby-lastordefault-pred-default", () => Show(a.DistinctBy(x => T("dk", x % 4)).LastOrDefault(v => T("p", v) > 100, -1))); Value("distinctby-lastordefault-pred-default-log", TakeLog());
        Outcome("distinctby-single", () => Show(a.DistinctBy(x => T("dk", x % 4)).Single())); Value("distinctby-single-log", TakeLog());
        Outcome("distinctby-singleordefault", () => Show(a.DistinctBy(x => T("dk", x % 4)).SingleOrDefault())); Value("distinctby-singleordefault-log", TakeLog());
        Outcome("distinctby-singleordefault-pred", () => Show(a.DistinctBy(x => T("dk", x % 4)).SingleOrDefault(v => T("p", v) == 14))); Value("distinctby-singleordefault-pred-log", TakeLog());
        Outcome("distinctby-singleordefault-default", () => Show(a.DistinctBy(x => T("dk", x % 4)).SingleOrDefault(-1))); Value("distinctby-singleordefault-default-log", TakeLog());
        Outcome("distinctby-singleordefault-pred-default", () => Show(a.DistinctBy(x => T("dk", x % 4)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("distinctby-singleordefault-pred-default-log", TakeLog());
        Outcome("distinctby-elementatordefault", () => Show(a.DistinctBy(x => T("dk", x % 4)).ElementAtOrDefault(20))); Value("distinctby-elementatordefault-log", TakeLog());
        Outcome("distinctby-max-selector", () => Show(a.DistinctBy(x => T("dk", x % 4)).Max(v => T("sel", v)))); Value("distinctby-max-selector-log", TakeLog());
        Outcome("distinctby-min", () => Show(a.DistinctBy(x => T("dk", x % 4)).Min())); Value("distinctby-min-log", TakeLog());
        Outcome("distinctby-average", () => Show(a.DistinctBy(x => T("dk", x % 4)).Average())); Value("distinctby-average-log", TakeLog());
        Outcome("distinctby-minby", () => Show(a.DistinctBy(x => T("dk", x % 4)).MinBy(v => T("mk", v % 3)))); Value("distinctby-minby-log", TakeLog());
        Outcome("distinctby-maxby", () => Show(a.DistinctBy(x => T("dk", x % 4)).MaxBy(v => T("mk", v % 3)))); Value("distinctby-maxby-log", TakeLog());
        Outcome("distinctby-todictionary-element", () => Show(a.DistinctBy(x => T("dk", x % 4)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("distinctby-todictionary-element-log", TakeLog());
        Outcome("distinctby-tohashset-comparer", () => Show(a.DistinctBy(x => T("dk", x % 4)).ToHashSet(tc))); Value("distinctby-tohashset-comparer-log", TakeLog());
        Outcome("distinctby-tohashset-comparer-default", () => Show(a.DistinctBy(x => T("dk", x % 4)).ToHashSet(EqualityComparer<int>.Default))); Value("distinctby-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("distinctby-contains-comparer", () => Show(a.DistinctBy(x => T("dk", x % 4)).Contains(14, tc))); Value("distinctby-contains-comparer-log", TakeLog());
        Outcome("distinctby-contains-comparer-default", () => Show(a.DistinctBy(x => T("dk", x % 4)).Contains(14, EqualityComparer<int>.Default))); Value("distinctby-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("distinctby-sequenceequal", () => Show(a.DistinctBy(x => T("dk", x % 4)).SequenceEqual(new[] { 4, 1, 3 }))); Value("distinctby-sequenceequal-log", TakeLog()); // fallback
    }
}
