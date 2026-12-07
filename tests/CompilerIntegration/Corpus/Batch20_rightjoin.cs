#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Join family, head rightjoin): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_rightjoin()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("rightjoin-count", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count())); Value("rightjoin-count-log", TakeLog());
        Outcome("rightjoin-count-pred", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count(v => T("p", v) > 2))); Value("rightjoin-count-pred-log", TakeLog());
        Outcome("rightjoin-longcount", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount())); Value("rightjoin-longcount-log", TakeLog());
        Outcome("rightjoin-any", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any())); Value("rightjoin-any-log", TakeLog());
        Outcome("rightjoin-any-pred", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any(v => T("p", v) > 3))); Value("rightjoin-any-pred-log", TakeLog());
        Outcome("rightjoin-all", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).All(v => T("p", v) > 0))); Value("rightjoin-all-log", TakeLog());
        Outcome("rightjoin-first", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First())); Value("rightjoin-first-log", TakeLog());
        Outcome("rightjoin-first-pred", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First(v => T("p", v) > 3))); Value("rightjoin-first-pred-log", TakeLog());
        Outcome("rightjoin-firstordefault", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault())); Value("rightjoin-firstordefault-log", TakeLog());
        Outcome("rightjoin-last", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last())); Value("rightjoin-last-log", TakeLog());
        Outcome("rightjoin-single-pred", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single(v => T("p", v) > 0))); Value("rightjoin-single-pred-log", TakeLog());
        Outcome("rightjoin-elementat", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAt(2))); Value("rightjoin-elementat-log", TakeLog());
        Outcome("rightjoin-contains", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14))); Value("rightjoin-contains-log", TakeLog());
        Outcome("rightjoin-sum", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum())); Value("rightjoin-sum-log", TakeLog());
        Outcome("rightjoin-sum-selector", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum(v => T("sel", v)))); Value("rightjoin-sum-selector-log", TakeLog());
        Outcome("rightjoin-max", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max())); Value("rightjoin-max-log", TakeLog());
        Outcome("rightjoin-min-selector", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min(v => T("sel", v)))); Value("rightjoin-min-selector-log", TakeLog());
        Outcome("rightjoin-average-selector", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average(v => T("sel", v)))); Value("rightjoin-average-selector-log", TakeLog());
        Outcome("rightjoin-aggregate", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate((s, v) => T("ag", s + v)))); Value("rightjoin-aggregate-log", TakeLog());
        Outcome("rightjoin-aggregate-seed", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("rightjoin-aggregate-seed-log", TakeLog());
        Outcome("rightjoin-aggregate-result", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("rightjoin-aggregate-result-log", TakeLog());
        Outcome("rightjoin-tohashset", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet())); Value("rightjoin-tohashset-log", TakeLog());
        Outcome("rightjoin-todictionary", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v)))); Value("rightjoin-todictionary-log", TakeLog());
        Outcome("rightjoin-toarray", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("rightjoin-toarray-log", TakeLog());
        Outcome("rightjoin-tolist", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToList())); Value("rightjoin-tolist-log", TakeLog());
        Outcome("rightjoin-longcount-pred", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount(v => T("p", v) > 2))); Value("rightjoin-longcount-pred-log", TakeLog());
        Outcome("rightjoin-firstordefault-pred", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 3))); Value("rightjoin-firstordefault-pred-log", TakeLog());
        Outcome("rightjoin-firstordefault-default", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(-1))); Value("rightjoin-firstordefault-default-log", TakeLog());
        Outcome("rightjoin-firstordefault-pred-default", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("rightjoin-firstordefault-pred-default-log", TakeLog());
        Outcome("rightjoin-last-pred", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last(v => T("p", v) > 3))); Value("rightjoin-last-pred-log", TakeLog());
        Outcome("rightjoin-lastordefault", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault())); Value("rightjoin-lastordefault-log", TakeLog());
        Outcome("rightjoin-lastordefault-pred-default", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault(v => T("p", v) > 100, -1))); Value("rightjoin-lastordefault-pred-default-log", TakeLog());
        Outcome("rightjoin-single", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single())); Value("rightjoin-single-log", TakeLog());
        Outcome("rightjoin-singleordefault", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault())); Value("rightjoin-singleordefault-log", TakeLog());
        Outcome("rightjoin-singleordefault-pred", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) == 14))); Value("rightjoin-singleordefault-pred-log", TakeLog());
        Outcome("rightjoin-singleordefault-default", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(-1))); Value("rightjoin-singleordefault-default-log", TakeLog());
        Outcome("rightjoin-singleordefault-pred-default", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("rightjoin-singleordefault-pred-default-log", TakeLog());
        Outcome("rightjoin-elementatordefault", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAtOrDefault(20))); Value("rightjoin-elementatordefault-log", TakeLog());
        Outcome("rightjoin-max-selector", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max(v => T("sel", v)))); Value("rightjoin-max-selector-log", TakeLog());
        Outcome("rightjoin-min", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min())); Value("rightjoin-min-log", TakeLog());
        Outcome("rightjoin-average", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average())); Value("rightjoin-average-log", TakeLog());
        Outcome("rightjoin-minby", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MinBy(v => T("mk", v % 3)))); Value("rightjoin-minby-log", TakeLog());
        Outcome("rightjoin-maxby", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MaxBy(v => T("mk", v % 3)))); Value("rightjoin-maxby-log", TakeLog());
        Outcome("rightjoin-todictionary-element", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("rightjoin-todictionary-element-log", TakeLog());
        Outcome("rightjoin-tohashset-comparer", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(tc))); Value("rightjoin-tohashset-comparer-log", TakeLog());
        Outcome("rightjoin-tohashset-comparer-default", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(EqualityComparer<int>.Default))); Value("rightjoin-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("rightjoin-contains-comparer", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, tc))); Value("rightjoin-contains-comparer-log", TakeLog());
        Outcome("rightjoin-contains-comparer-default", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, EqualityComparer<int>.Default))); Value("rightjoin-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("rightjoin-sequenceequal", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SequenceEqual(new[] { 4, 1, 3 }))); Value("rightjoin-sequenceequal-log", TakeLog()); // fallback
    }
}
