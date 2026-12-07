#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Join family, head groupjoin): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_groupjoin()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("groupjoin-count", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Count())); Value("groupjoin-count-log", TakeLog());
        Outcome("groupjoin-count-pred", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Count(v => T("p", v) > 2))); Value("groupjoin-count-pred-log", TakeLog());
        Outcome("groupjoin-longcount", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).LongCount())); Value("groupjoin-longcount-log", TakeLog());
        Outcome("groupjoin-any", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Any())); Value("groupjoin-any-log", TakeLog());
        Outcome("groupjoin-any-pred", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Any(v => T("p", v) > 3))); Value("groupjoin-any-pred-log", TakeLog());
        Outcome("groupjoin-all", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).All(v => T("p", v) > 0))); Value("groupjoin-all-log", TakeLog());
        Outcome("groupjoin-first", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).First())); Value("groupjoin-first-log", TakeLog());
        Outcome("groupjoin-first-pred", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).First(v => T("p", v) > 3))); Value("groupjoin-first-pred-log", TakeLog());
        Outcome("groupjoin-firstordefault", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).FirstOrDefault())); Value("groupjoin-firstordefault-log", TakeLog());
        Outcome("groupjoin-last", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Last())); Value("groupjoin-last-log", TakeLog());
        Outcome("groupjoin-single-pred", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Single(v => T("p", v) > 0))); Value("groupjoin-single-pred-log", TakeLog());
        Outcome("groupjoin-elementat", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).ElementAt(2))); Value("groupjoin-elementat-log", TakeLog());
        Outcome("groupjoin-contains", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Contains(14))); Value("groupjoin-contains-log", TakeLog());
        Outcome("groupjoin-sum", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Sum())); Value("groupjoin-sum-log", TakeLog());
        Outcome("groupjoin-sum-selector", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Sum(v => T("sel", v)))); Value("groupjoin-sum-selector-log", TakeLog());
        Outcome("groupjoin-max", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Max())); Value("groupjoin-max-log", TakeLog());
        Outcome("groupjoin-min-selector", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Min(v => T("sel", v)))); Value("groupjoin-min-selector-log", TakeLog());
        Outcome("groupjoin-average-selector", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Average(v => T("sel", v)))); Value("groupjoin-average-selector-log", TakeLog());
        Outcome("groupjoin-aggregate", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Aggregate((s, v) => T("ag", s + v)))); Value("groupjoin-aggregate-log", TakeLog());
        Outcome("groupjoin-aggregate-seed", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("groupjoin-aggregate-seed-log", TakeLog());
        Outcome("groupjoin-aggregate-result", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("groupjoin-aggregate-result-log", TakeLog());
        Outcome("groupjoin-tohashset", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).ToHashSet())); Value("groupjoin-tohashset-log", TakeLog());
        Outcome("groupjoin-todictionary", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).ToDictionary(v => T("dk", v)))); Value("groupjoin-todictionary-log", TakeLog());
        Outcome("groupjoin-toarray", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).ToArray())); Value("groupjoin-toarray-log", TakeLog());
        Outcome("groupjoin-tolist", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).ToList())); Value("groupjoin-tolist-log", TakeLog());
        Outcome("groupjoin-longcount-pred", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).LongCount(v => T("p", v) > 2))); Value("groupjoin-longcount-pred-log", TakeLog());
        Outcome("groupjoin-firstordefault-pred", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).FirstOrDefault(v => T("p", v) > 3))); Value("groupjoin-firstordefault-pred-log", TakeLog());
        Outcome("groupjoin-firstordefault-default", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).FirstOrDefault(-1))); Value("groupjoin-firstordefault-default-log", TakeLog());
        Outcome("groupjoin-firstordefault-pred-default", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("groupjoin-firstordefault-pred-default-log", TakeLog());
        Outcome("groupjoin-last-pred", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Last(v => T("p", v) > 3))); Value("groupjoin-last-pred-log", TakeLog());
        Outcome("groupjoin-lastordefault", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).LastOrDefault())); Value("groupjoin-lastordefault-log", TakeLog());
        Outcome("groupjoin-lastordefault-pred-default", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).LastOrDefault(v => T("p", v) > 100, -1))); Value("groupjoin-lastordefault-pred-default-log", TakeLog());
        Outcome("groupjoin-single", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Single())); Value("groupjoin-single-log", TakeLog());
        Outcome("groupjoin-singleordefault", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).SingleOrDefault())); Value("groupjoin-singleordefault-log", TakeLog());
        Outcome("groupjoin-singleordefault-pred", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).SingleOrDefault(v => T("p", v) == 14))); Value("groupjoin-singleordefault-pred-log", TakeLog());
        Outcome("groupjoin-singleordefault-default", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).SingleOrDefault(-1))); Value("groupjoin-singleordefault-default-log", TakeLog());
        Outcome("groupjoin-singleordefault-pred-default", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("groupjoin-singleordefault-pred-default-log", TakeLog());
        Outcome("groupjoin-elementatordefault", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).ElementAtOrDefault(20))); Value("groupjoin-elementatordefault-log", TakeLog());
        Outcome("groupjoin-max-selector", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Max(v => T("sel", v)))); Value("groupjoin-max-selector-log", TakeLog());
        Outcome("groupjoin-min", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Min())); Value("groupjoin-min-log", TakeLog());
        Outcome("groupjoin-average", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Average())); Value("groupjoin-average-log", TakeLog());
        Outcome("groupjoin-minby", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).MinBy(v => T("mk", v % 3)))); Value("groupjoin-minby-log", TakeLog());
        Outcome("groupjoin-maxby", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).MaxBy(v => T("mk", v % 3)))); Value("groupjoin-maxby-log", TakeLog());
        Outcome("groupjoin-todictionary-element", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("groupjoin-todictionary-element-log", TakeLog());
        Outcome("groupjoin-tohashset-comparer", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).ToHashSet(tc))); Value("groupjoin-tohashset-comparer-log", TakeLog());
        Outcome("groupjoin-tohashset-comparer-default", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).ToHashSet(EqualityComparer<int>.Default))); Value("groupjoin-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("groupjoin-contains-comparer", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Contains(14, tc))); Value("groupjoin-contains-comparer-log", TakeLog());
        Outcome("groupjoin-contains-comparer-default", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).Contains(14, EqualityComparer<int>.Default))); Value("groupjoin-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("groupjoin-sequenceequal", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + string.Join("", ys).Length)).SequenceEqual(new[] { 4, 1, 3 }))); Value("groupjoin-sequenceequal-log", TakeLog()); // fallback
    }
}
