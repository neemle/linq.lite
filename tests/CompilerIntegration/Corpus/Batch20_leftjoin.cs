#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Join family, head leftjoin): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_leftjoin()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("leftjoin-count", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count())); Value("leftjoin-count-log", TakeLog());
        Outcome("leftjoin-count-pred", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count(v => T("p", v) > 2))); Value("leftjoin-count-pred-log", TakeLog());
        Outcome("leftjoin-longcount", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount())); Value("leftjoin-longcount-log", TakeLog());
        Outcome("leftjoin-any", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any())); Value("leftjoin-any-log", TakeLog());
        Outcome("leftjoin-any-pred", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any(v => T("p", v) > 3))); Value("leftjoin-any-pred-log", TakeLog());
        Outcome("leftjoin-all", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).All(v => T("p", v) > 0))); Value("leftjoin-all-log", TakeLog());
        Outcome("leftjoin-first", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First())); Value("leftjoin-first-log", TakeLog());
        Outcome("leftjoin-first-pred", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First(v => T("p", v) > 3))); Value("leftjoin-first-pred-log", TakeLog());
        Outcome("leftjoin-firstordefault", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault())); Value("leftjoin-firstordefault-log", TakeLog());
        Outcome("leftjoin-last", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last())); Value("leftjoin-last-log", TakeLog());
        Outcome("leftjoin-single-pred", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single(v => T("p", v) > 0))); Value("leftjoin-single-pred-log", TakeLog());
        Outcome("leftjoin-elementat", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAt(2))); Value("leftjoin-elementat-log", TakeLog());
        Outcome("leftjoin-contains", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14))); Value("leftjoin-contains-log", TakeLog());
        Outcome("leftjoin-sum", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum())); Value("leftjoin-sum-log", TakeLog());
        Outcome("leftjoin-sum-selector", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum(v => T("sel", v)))); Value("leftjoin-sum-selector-log", TakeLog());
        Outcome("leftjoin-max", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max())); Value("leftjoin-max-log", TakeLog());
        Outcome("leftjoin-min-selector", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min(v => T("sel", v)))); Value("leftjoin-min-selector-log", TakeLog());
        Outcome("leftjoin-average-selector", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average(v => T("sel", v)))); Value("leftjoin-average-selector-log", TakeLog());
        Outcome("leftjoin-aggregate", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate((s, v) => T("ag", s + v)))); Value("leftjoin-aggregate-log", TakeLog());
        Outcome("leftjoin-aggregate-seed", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("leftjoin-aggregate-seed-log", TakeLog());
        Outcome("leftjoin-aggregate-result", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("leftjoin-aggregate-result-log", TakeLog());
        Outcome("leftjoin-tohashset", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet())); Value("leftjoin-tohashset-log", TakeLog());
        Outcome("leftjoin-todictionary", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v)))); Value("leftjoin-todictionary-log", TakeLog());
        Outcome("leftjoin-toarray", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("leftjoin-toarray-log", TakeLog());
        Outcome("leftjoin-tolist", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToList())); Value("leftjoin-tolist-log", TakeLog());
        Outcome("leftjoin-longcount-pred", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount(v => T("p", v) > 2))); Value("leftjoin-longcount-pred-log", TakeLog());
        Outcome("leftjoin-firstordefault-pred", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 3))); Value("leftjoin-firstordefault-pred-log", TakeLog());
        Outcome("leftjoin-firstordefault-default", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(-1))); Value("leftjoin-firstordefault-default-log", TakeLog());
        Outcome("leftjoin-firstordefault-pred-default", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("leftjoin-firstordefault-pred-default-log", TakeLog());
        Outcome("leftjoin-last-pred", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last(v => T("p", v) > 3))); Value("leftjoin-last-pred-log", TakeLog());
        Outcome("leftjoin-lastordefault", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault())); Value("leftjoin-lastordefault-log", TakeLog());
        Outcome("leftjoin-lastordefault-pred-default", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault(v => T("p", v) > 100, -1))); Value("leftjoin-lastordefault-pred-default-log", TakeLog());
        Outcome("leftjoin-single", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single())); Value("leftjoin-single-log", TakeLog());
        Outcome("leftjoin-singleordefault", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault())); Value("leftjoin-singleordefault-log", TakeLog());
        Outcome("leftjoin-singleordefault-pred", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) == 14))); Value("leftjoin-singleordefault-pred-log", TakeLog());
        Outcome("leftjoin-singleordefault-default", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(-1))); Value("leftjoin-singleordefault-default-log", TakeLog());
        Outcome("leftjoin-singleordefault-pred-default", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("leftjoin-singleordefault-pred-default-log", TakeLog());
        Outcome("leftjoin-elementatordefault", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAtOrDefault(20))); Value("leftjoin-elementatordefault-log", TakeLog());
        Outcome("leftjoin-max-selector", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max(v => T("sel", v)))); Value("leftjoin-max-selector-log", TakeLog());
        Outcome("leftjoin-min", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min())); Value("leftjoin-min-log", TakeLog());
        Outcome("leftjoin-average", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average())); Value("leftjoin-average-log", TakeLog());
        Outcome("leftjoin-minby", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MinBy(v => T("mk", v % 3)))); Value("leftjoin-minby-log", TakeLog());
        Outcome("leftjoin-maxby", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MaxBy(v => T("mk", v % 3)))); Value("leftjoin-maxby-log", TakeLog());
        Outcome("leftjoin-todictionary-element", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("leftjoin-todictionary-element-log", TakeLog());
        Outcome("leftjoin-tohashset-comparer", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(tc))); Value("leftjoin-tohashset-comparer-log", TakeLog());
        Outcome("leftjoin-tohashset-comparer-default", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(EqualityComparer<int>.Default))); Value("leftjoin-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("leftjoin-contains-comparer", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, tc))); Value("leftjoin-contains-comparer-log", TakeLog());
        Outcome("leftjoin-contains-comparer-default", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, EqualityComparer<int>.Default))); Value("leftjoin-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("leftjoin-sequenceequal", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SequenceEqual(new[] { 4, 1, 3 }))); Value("leftjoin-sequenceequal-log", TakeLog()); // fallback
    }
}
