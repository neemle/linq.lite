#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Join family, head join-list): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_join_list()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("join-list-count", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count())); Value("join-list-count-log", TakeLog());
        Outcome("join-list-count-pred", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count(v => T("p", v) > 2))); Value("join-list-count-pred-log", TakeLog());
        Outcome("join-list-longcount", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount())); Value("join-list-longcount-log", TakeLog());
        Outcome("join-list-any", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any())); Value("join-list-any-log", TakeLog());
        Outcome("join-list-any-pred", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any(v => T("p", v) > 3))); Value("join-list-any-pred-log", TakeLog());
        Outcome("join-list-all", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).All(v => T("p", v) > 0))); Value("join-list-all-log", TakeLog());
        Outcome("join-list-first", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First())); Value("join-list-first-log", TakeLog());
        Outcome("join-list-first-pred", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First(v => T("p", v) > 3))); Value("join-list-first-pred-log", TakeLog());
        Outcome("join-list-firstordefault", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault())); Value("join-list-firstordefault-log", TakeLog());
        Outcome("join-list-last", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last())); Value("join-list-last-log", TakeLog());
        Outcome("join-list-single-pred", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single(v => T("p", v) > 0))); Value("join-list-single-pred-log", TakeLog());
        Outcome("join-list-elementat", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAt(2))); Value("join-list-elementat-log", TakeLog());
        Outcome("join-list-contains", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14))); Value("join-list-contains-log", TakeLog());
        Outcome("join-list-sum", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum())); Value("join-list-sum-log", TakeLog());
        Outcome("join-list-sum-selector", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum(v => T("sel", v)))); Value("join-list-sum-selector-log", TakeLog());
        Outcome("join-list-max", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max())); Value("join-list-max-log", TakeLog());
        Outcome("join-list-min-selector", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min(v => T("sel", v)))); Value("join-list-min-selector-log", TakeLog());
        Outcome("join-list-average-selector", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average(v => T("sel", v)))); Value("join-list-average-selector-log", TakeLog());
        Outcome("join-list-aggregate", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate((s, v) => T("ag", s + v)))); Value("join-list-aggregate-log", TakeLog());
        Outcome("join-list-aggregate-seed", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("join-list-aggregate-seed-log", TakeLog());
        Outcome("join-list-aggregate-result", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("join-list-aggregate-result-log", TakeLog());
        Outcome("join-list-tohashset", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet())); Value("join-list-tohashset-log", TakeLog());
        Outcome("join-list-todictionary", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v)))); Value("join-list-todictionary-log", TakeLog());
        Outcome("join-list-toarray", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("join-list-toarray-log", TakeLog());
        Outcome("join-list-tolist", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToList())); Value("join-list-tolist-log", TakeLog());
        Outcome("join-list-longcount-pred", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount(v => T("p", v) > 2))); Value("join-list-longcount-pred-log", TakeLog());
        Outcome("join-list-firstordefault-pred", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 3))); Value("join-list-firstordefault-pred-log", TakeLog());
        Outcome("join-list-firstordefault-default", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(-1))); Value("join-list-firstordefault-default-log", TakeLog());
        Outcome("join-list-firstordefault-pred-default", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("join-list-firstordefault-pred-default-log", TakeLog());
        Outcome("join-list-last-pred", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last(v => T("p", v) > 3))); Value("join-list-last-pred-log", TakeLog());
        Outcome("join-list-lastordefault", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault())); Value("join-list-lastordefault-log", TakeLog());
        Outcome("join-list-lastordefault-pred-default", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault(v => T("p", v) > 100, -1))); Value("join-list-lastordefault-pred-default-log", TakeLog());
        Outcome("join-list-single", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single())); Value("join-list-single-log", TakeLog());
        Outcome("join-list-singleordefault", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault())); Value("join-list-singleordefault-log", TakeLog());
        Outcome("join-list-singleordefault-pred", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) == 14))); Value("join-list-singleordefault-pred-log", TakeLog());
        Outcome("join-list-singleordefault-default", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(-1))); Value("join-list-singleordefault-default-log", TakeLog());
        Outcome("join-list-singleordefault-pred-default", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("join-list-singleordefault-pred-default-log", TakeLog());
        Outcome("join-list-elementatordefault", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAtOrDefault(20))); Value("join-list-elementatordefault-log", TakeLog());
        Outcome("join-list-max-selector", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max(v => T("sel", v)))); Value("join-list-max-selector-log", TakeLog());
        Outcome("join-list-min", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min())); Value("join-list-min-log", TakeLog());
        Outcome("join-list-average", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average())); Value("join-list-average-log", TakeLog());
        Outcome("join-list-minby", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MinBy(v => T("mk", v % 3)))); Value("join-list-minby-log", TakeLog());
        Outcome("join-list-maxby", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MaxBy(v => T("mk", v % 3)))); Value("join-list-maxby-log", TakeLog());
        Outcome("join-list-todictionary-element", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("join-list-todictionary-element-log", TakeLog());
        Outcome("join-list-tohashset-comparer", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(tc))); Value("join-list-tohashset-comparer-log", TakeLog());
        Outcome("join-list-tohashset-comparer-default", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(EqualityComparer<int>.Default))); Value("join-list-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("join-list-contains-comparer", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, tc))); Value("join-list-contains-comparer-log", TakeLog());
        Outcome("join-list-contains-comparer-default", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, EqualityComparer<int>.Default))); Value("join-list-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("join-list-sequenceequal", () => Show(la.Join(lb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SequenceEqual(new[] { 4, 1, 3 }))); Value("join-list-sequenceequal-log", TakeLog()); // fallback
    }
}
