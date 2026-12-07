#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Join family, head join): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_join()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("join-count", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count())); Value("join-count-log", TakeLog());
        Outcome("join-count-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count(v => T("p", v) > 2))); Value("join-count-pred-log", TakeLog());
        Outcome("join-longcount", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount())); Value("join-longcount-log", TakeLog());
        Outcome("join-any", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any())); Value("join-any-log", TakeLog());
        Outcome("join-any-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any(v => T("p", v) > 3))); Value("join-any-pred-log", TakeLog());
        Outcome("join-all", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).All(v => T("p", v) > 0))); Value("join-all-log", TakeLog());
        Outcome("join-first", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First())); Value("join-first-log", TakeLog());
        Outcome("join-first-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First(v => T("p", v) > 3))); Value("join-first-pred-log", TakeLog());
        Outcome("join-firstordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault())); Value("join-firstordefault-log", TakeLog());
        Outcome("join-last", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last())); Value("join-last-log", TakeLog());
        Outcome("join-single-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single(v => T("p", v) > 0))); Value("join-single-pred-log", TakeLog());
        Outcome("join-elementat", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAt(2))); Value("join-elementat-log", TakeLog());
        Outcome("join-contains", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14))); Value("join-contains-log", TakeLog());
        Outcome("join-sum", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum())); Value("join-sum-log", TakeLog());
        Outcome("join-sum-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum(v => T("sel", v)))); Value("join-sum-selector-log", TakeLog());
        Outcome("join-max", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max())); Value("join-max-log", TakeLog());
        Outcome("join-min-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min(v => T("sel", v)))); Value("join-min-selector-log", TakeLog());
        Outcome("join-average-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average(v => T("sel", v)))); Value("join-average-selector-log", TakeLog());
        Outcome("join-aggregate", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate((s, v) => T("ag", s + v)))); Value("join-aggregate-log", TakeLog());
        Outcome("join-aggregate-seed", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("join-aggregate-seed-log", TakeLog());
        Outcome("join-aggregate-result", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("join-aggregate-result-log", TakeLog());
        Outcome("join-tohashset", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet())); Value("join-tohashset-log", TakeLog());
        Outcome("join-todictionary", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v)))); Value("join-todictionary-log", TakeLog());
        Outcome("join-toarray", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("join-toarray-log", TakeLog());
        Outcome("join-tolist", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToList())); Value("join-tolist-log", TakeLog());
        Outcome("join-longcount-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount(v => T("p", v) > 2))); Value("join-longcount-pred-log", TakeLog());
        Outcome("join-firstordefault-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 3))); Value("join-firstordefault-pred-log", TakeLog());
        Outcome("join-firstordefault-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(-1))); Value("join-firstordefault-default-log", TakeLog());
        Outcome("join-firstordefault-pred-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("join-firstordefault-pred-default-log", TakeLog());
        Outcome("join-last-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last(v => T("p", v) > 3))); Value("join-last-pred-log", TakeLog());
        Outcome("join-lastordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault())); Value("join-lastordefault-log", TakeLog());
        Outcome("join-lastordefault-pred-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault(v => T("p", v) > 100, -1))); Value("join-lastordefault-pred-default-log", TakeLog());
        Outcome("join-single", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single())); Value("join-single-log", TakeLog());
        Outcome("join-singleordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault())); Value("join-singleordefault-log", TakeLog());
        Outcome("join-singleordefault-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) == 14))); Value("join-singleordefault-pred-log", TakeLog());
        Outcome("join-singleordefault-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(-1))); Value("join-singleordefault-default-log", TakeLog());
        Outcome("join-singleordefault-pred-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("join-singleordefault-pred-default-log", TakeLog());
        Outcome("join-elementatordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAtOrDefault(20))); Value("join-elementatordefault-log", TakeLog());
        Outcome("join-max-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max(v => T("sel", v)))); Value("join-max-selector-log", TakeLog());
        Outcome("join-min", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min())); Value("join-min-log", TakeLog());
        Outcome("join-average", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average())); Value("join-average-log", TakeLog());
        Outcome("join-minby", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MinBy(v => T("mk", v % 3)))); Value("join-minby-log", TakeLog());
        Outcome("join-maxby", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MaxBy(v => T("mk", v % 3)))); Value("join-maxby-log", TakeLog());
        Outcome("join-todictionary-element", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("join-todictionary-element-log", TakeLog());
        Outcome("join-tohashset-comparer", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(tc))); Value("join-tohashset-comparer-log", TakeLog());
        Outcome("join-tohashset-comparer-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(EqualityComparer<int>.Default))); Value("join-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("join-contains-comparer", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, tc))); Value("join-contains-comparer-log", TakeLog());
        Outcome("join-contains-comparer-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, EqualityComparer<int>.Default))); Value("join-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("join-sequenceequal", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SequenceEqual(new[] { 4, 1, 3 }))); Value("join-sequenceequal-log", TakeLog()); // fallback
    }
}
