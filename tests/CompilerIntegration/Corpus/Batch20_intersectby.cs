#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head intersectby): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_intersectby()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("intersectby-count", () => Show(a.IntersectBy(b, x => T("ik", x)).Count())); Value("intersectby-count-log", TakeLog());
        Outcome("intersectby-count-pred", () => Show(a.IntersectBy(b, x => T("ik", x)).Count(v => T("p", v) > 2))); Value("intersectby-count-pred-log", TakeLog());
        Outcome("intersectby-longcount", () => Show(a.IntersectBy(b, x => T("ik", x)).LongCount())); Value("intersectby-longcount-log", TakeLog());
        Outcome("intersectby-any", () => Show(a.IntersectBy(b, x => T("ik", x)).Any())); Value("intersectby-any-log", TakeLog());
        Outcome("intersectby-any-pred", () => Show(a.IntersectBy(b, x => T("ik", x)).Any(v => T("p", v) > 3))); Value("intersectby-any-pred-log", TakeLog());
        Outcome("intersectby-all", () => Show(a.IntersectBy(b, x => T("ik", x)).All(v => T("p", v) > 0))); Value("intersectby-all-log", TakeLog());
        Outcome("intersectby-first", () => Show(a.IntersectBy(b, x => T("ik", x)).First())); Value("intersectby-first-log", TakeLog());
        Outcome("intersectby-first-pred", () => Show(a.IntersectBy(b, x => T("ik", x)).First(v => T("p", v) > 3))); Value("intersectby-first-pred-log", TakeLog());
        Outcome("intersectby-firstordefault", () => Show(a.IntersectBy(b, x => T("ik", x)).FirstOrDefault())); Value("intersectby-firstordefault-log", TakeLog());
        Outcome("intersectby-last", () => Show(a.IntersectBy(b, x => T("ik", x)).Last())); Value("intersectby-last-log", TakeLog());
        Outcome("intersectby-single-pred", () => Show(a.IntersectBy(b, x => T("ik", x)).Single(v => T("p", v) > 0))); Value("intersectby-single-pred-log", TakeLog());
        Outcome("intersectby-elementat", () => Show(a.IntersectBy(b, x => T("ik", x)).ElementAt(2))); Value("intersectby-elementat-log", TakeLog()); // fallback
        Outcome("intersectby-contains", () => Show(a.IntersectBy(b, x => T("ik", x)).Contains(14))); Value("intersectby-contains-log", TakeLog());
        Outcome("intersectby-sum", () => Show(a.IntersectBy(b, x => T("ik", x)).Sum())); Value("intersectby-sum-log", TakeLog());
        Outcome("intersectby-sum-selector", () => Show(a.IntersectBy(b, x => T("ik", x)).Sum(v => T("sel", v)))); Value("intersectby-sum-selector-log", TakeLog());
        Outcome("intersectby-max", () => Show(a.IntersectBy(b, x => T("ik", x)).Max())); Value("intersectby-max-log", TakeLog());
        Outcome("intersectby-min-selector", () => Show(a.IntersectBy(b, x => T("ik", x)).Min(v => T("sel", v)))); Value("intersectby-min-selector-log", TakeLog());
        Outcome("intersectby-average-selector", () => Show(a.IntersectBy(b, x => T("ik", x)).Average(v => T("sel", v)))); Value("intersectby-average-selector-log", TakeLog());
        Outcome("intersectby-aggregate", () => Show(a.IntersectBy(b, x => T("ik", x)).Aggregate((s, v) => T("ag", s + v)))); Value("intersectby-aggregate-log", TakeLog());
        Outcome("intersectby-aggregate-seed", () => Show(a.IntersectBy(b, x => T("ik", x)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("intersectby-aggregate-seed-log", TakeLog());
        Outcome("intersectby-aggregate-result", () => Show(a.IntersectBy(b, x => T("ik", x)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("intersectby-aggregate-result-log", TakeLog());
        Outcome("intersectby-tohashset", () => Show(a.IntersectBy(b, x => T("ik", x)).ToHashSet())); Value("intersectby-tohashset-log", TakeLog());
        Outcome("intersectby-todictionary", () => Show(a.IntersectBy(b, x => T("ik", x)).ToDictionary(v => T("dk", v)))); Value("intersectby-todictionary-log", TakeLog());
        Outcome("intersectby-toarray", () => Show(a.IntersectBy(b, x => T("ik", x)).ToArray())); Value("intersectby-toarray-log", TakeLog());
        Outcome("intersectby-tolist", () => Show(a.IntersectBy(b, x => T("ik", x)).ToList())); Value("intersectby-tolist-log", TakeLog());
        Outcome("intersectby-longcount-pred", () => Show(a.IntersectBy(b, x => T("ik", x)).LongCount(v => T("p", v) > 2))); Value("intersectby-longcount-pred-log", TakeLog());
        Outcome("intersectby-firstordefault-pred", () => Show(a.IntersectBy(b, x => T("ik", x)).FirstOrDefault(v => T("p", v) > 3))); Value("intersectby-firstordefault-pred-log", TakeLog());
        Outcome("intersectby-firstordefault-default", () => Show(a.IntersectBy(b, x => T("ik", x)).FirstOrDefault(-1))); Value("intersectby-firstordefault-default-log", TakeLog());
        Outcome("intersectby-firstordefault-pred-default", () => Show(a.IntersectBy(b, x => T("ik", x)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("intersectby-firstordefault-pred-default-log", TakeLog());
        Outcome("intersectby-last-pred", () => Show(a.IntersectBy(b, x => T("ik", x)).Last(v => T("p", v) > 3))); Value("intersectby-last-pred-log", TakeLog());
        Outcome("intersectby-lastordefault", () => Show(a.IntersectBy(b, x => T("ik", x)).LastOrDefault())); Value("intersectby-lastordefault-log", TakeLog());
        Outcome("intersectby-lastordefault-pred-default", () => Show(a.IntersectBy(b, x => T("ik", x)).LastOrDefault(v => T("p", v) > 100, -1))); Value("intersectby-lastordefault-pred-default-log", TakeLog());
        Outcome("intersectby-single", () => Show(a.IntersectBy(b, x => T("ik", x)).Single())); Value("intersectby-single-log", TakeLog());
        Outcome("intersectby-singleordefault", () => Show(a.IntersectBy(b, x => T("ik", x)).SingleOrDefault())); Value("intersectby-singleordefault-log", TakeLog());
        Outcome("intersectby-singleordefault-pred", () => Show(a.IntersectBy(b, x => T("ik", x)).SingleOrDefault(v => T("p", v) == 14))); Value("intersectby-singleordefault-pred-log", TakeLog());
        Outcome("intersectby-singleordefault-default", () => Show(a.IntersectBy(b, x => T("ik", x)).SingleOrDefault(-1))); Value("intersectby-singleordefault-default-log", TakeLog());
        Outcome("intersectby-singleordefault-pred-default", () => Show(a.IntersectBy(b, x => T("ik", x)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("intersectby-singleordefault-pred-default-log", TakeLog());
        Outcome("intersectby-elementatordefault", () => Show(a.IntersectBy(b, x => T("ik", x)).ElementAtOrDefault(20))); Value("intersectby-elementatordefault-log", TakeLog()); // fallback
        Outcome("intersectby-max-selector", () => Show(a.IntersectBy(b, x => T("ik", x)).Max(v => T("sel", v)))); Value("intersectby-max-selector-log", TakeLog());
        Outcome("intersectby-min", () => Show(a.IntersectBy(b, x => T("ik", x)).Min())); Value("intersectby-min-log", TakeLog());
        Outcome("intersectby-average", () => Show(a.IntersectBy(b, x => T("ik", x)).Average())); Value("intersectby-average-log", TakeLog());
        Outcome("intersectby-minby", () => Show(a.IntersectBy(b, x => T("ik", x)).MinBy(v => T("mk", v % 3)))); Value("intersectby-minby-log", TakeLog());
        Outcome("intersectby-maxby", () => Show(a.IntersectBy(b, x => T("ik", x)).MaxBy(v => T("mk", v % 3)))); Value("intersectby-maxby-log", TakeLog());
        Outcome("intersectby-todictionary-element", () => Show(a.IntersectBy(b, x => T("ik", x)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("intersectby-todictionary-element-log", TakeLog());
        Outcome("intersectby-tohashset-comparer", () => Show(a.IntersectBy(b, x => T("ik", x)).ToHashSet(tc))); Value("intersectby-tohashset-comparer-log", TakeLog());
        Outcome("intersectby-tohashset-comparer-default", () => Show(a.IntersectBy(b, x => T("ik", x)).ToHashSet(EqualityComparer<int>.Default))); Value("intersectby-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("intersectby-contains-comparer", () => Show(a.IntersectBy(b, x => T("ik", x)).Contains(14, tc))); Value("intersectby-contains-comparer-log", TakeLog());
        Outcome("intersectby-contains-comparer-default", () => Show(a.IntersectBy(b, x => T("ik", x)).Contains(14, EqualityComparer<int>.Default))); Value("intersectby-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("intersectby-sequenceequal", () => Show(a.IntersectBy(b, x => T("ik", x)).SequenceEqual(new[] { 4, 1, 3 }))); Value("intersectby-sequenceequal-log", TakeLog()); // fallback
    }
}
