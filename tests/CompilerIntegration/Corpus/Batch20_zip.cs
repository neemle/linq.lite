#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head zip): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_zip()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("zip-count", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Count())); Value("zip-count-log", TakeLog());
        Outcome("zip-count-pred", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Count(v => T("p", v) > 2))); Value("zip-count-pred-log", TakeLog());
        Outcome("zip-longcount", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).LongCount())); Value("zip-longcount-log", TakeLog());
        Outcome("zip-any", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Any())); Value("zip-any-log", TakeLog());
        Outcome("zip-any-pred", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Any(v => T("p", v) > 3))); Value("zip-any-pred-log", TakeLog());
        Outcome("zip-all", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).All(v => T("p", v) > 0))); Value("zip-all-log", TakeLog());
        Outcome("zip-first", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).First())); Value("zip-first-log", TakeLog());
        Outcome("zip-first-pred", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).First(v => T("p", v) > 3))); Value("zip-first-pred-log", TakeLog());
        Outcome("zip-firstordefault", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).FirstOrDefault())); Value("zip-firstordefault-log", TakeLog());
        Outcome("zip-last", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Last())); Value("zip-last-log", TakeLog()); // fallback
        Outcome("zip-single-pred", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Single(v => T("p", v) > 0))); Value("zip-single-pred-log", TakeLog());
        Outcome("zip-elementat", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).ElementAt(2))); Value("zip-elementat-log", TakeLog()); // fallback
        Outcome("zip-contains", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Contains(14))); Value("zip-contains-log", TakeLog());
        Outcome("zip-sum", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Sum())); Value("zip-sum-log", TakeLog());
        Outcome("zip-sum-selector", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Sum(v => T("sel", v)))); Value("zip-sum-selector-log", TakeLog());
        Outcome("zip-max", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Max())); Value("zip-max-log", TakeLog());
        Outcome("zip-min-selector", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Min(v => T("sel", v)))); Value("zip-min-selector-log", TakeLog());
        Outcome("zip-average-selector", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Average(v => T("sel", v)))); Value("zip-average-selector-log", TakeLog());
        Outcome("zip-aggregate", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Aggregate((s, v) => T("ag", s + v)))); Value("zip-aggregate-log", TakeLog());
        Outcome("zip-aggregate-seed", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("zip-aggregate-seed-log", TakeLog());
        Outcome("zip-aggregate-result", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("zip-aggregate-result-log", TakeLog());
        Outcome("zip-tohashset", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).ToHashSet())); Value("zip-tohashset-log", TakeLog());
        Outcome("zip-todictionary", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).ToDictionary(v => T("dk", v)))); Value("zip-todictionary-log", TakeLog()); // fallback
        Outcome("zip-toarray", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).ToArray())); Value("zip-toarray-log", TakeLog());
        Outcome("zip-tolist", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).ToList())); Value("zip-tolist-log", TakeLog());
        Outcome("zip-longcount-pred", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).LongCount(v => T("p", v) > 2))); Value("zip-longcount-pred-log", TakeLog());
        Outcome("zip-firstordefault-pred", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).FirstOrDefault(v => T("p", v) > 3))); Value("zip-firstordefault-pred-log", TakeLog());
        Outcome("zip-firstordefault-default", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).FirstOrDefault(-1))); Value("zip-firstordefault-default-log", TakeLog());
        Outcome("zip-firstordefault-pred-default", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("zip-firstordefault-pred-default-log", TakeLog());
        Outcome("zip-last-pred", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Last(v => T("p", v) > 3))); Value("zip-last-pred-log", TakeLog()); // fallback
        Outcome("zip-lastordefault", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).LastOrDefault())); Value("zip-lastordefault-log", TakeLog()); // fallback
        Outcome("zip-lastordefault-pred-default", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).LastOrDefault(v => T("p", v) > 100, -1))); Value("zip-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("zip-single", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Single())); Value("zip-single-log", TakeLog());
        Outcome("zip-singleordefault", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).SingleOrDefault())); Value("zip-singleordefault-log", TakeLog());
        Outcome("zip-singleordefault-pred", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).SingleOrDefault(v => T("p", v) == 14))); Value("zip-singleordefault-pred-log", TakeLog());
        Outcome("zip-singleordefault-default", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).SingleOrDefault(-1))); Value("zip-singleordefault-default-log", TakeLog());
        Outcome("zip-singleordefault-pred-default", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("zip-singleordefault-pred-default-log", TakeLog());
        Outcome("zip-elementatordefault", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).ElementAtOrDefault(20))); Value("zip-elementatordefault-log", TakeLog()); // fallback
        Outcome("zip-max-selector", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Max(v => T("sel", v)))); Value("zip-max-selector-log", TakeLog());
        Outcome("zip-min", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Min())); Value("zip-min-log", TakeLog());
        Outcome("zip-average", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Average())); Value("zip-average-log", TakeLog());
        Outcome("zip-minby", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).MinBy(v => T("mk", v % 3)))); Value("zip-minby-log", TakeLog());
        Outcome("zip-maxby", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).MaxBy(v => T("mk", v % 3)))); Value("zip-maxby-log", TakeLog());
        Outcome("zip-todictionary-element", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("zip-todictionary-element-log", TakeLog()); // fallback
        Outcome("zip-tohashset-comparer", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).ToHashSet(tc))); Value("zip-tohashset-comparer-log", TakeLog());
        Outcome("zip-tohashset-comparer-default", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).ToHashSet(EqualityComparer<int>.Default))); Value("zip-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("zip-contains-comparer", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Contains(14, tc))); Value("zip-contains-comparer-log", TakeLog());
        Outcome("zip-contains-comparer-default", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).Contains(14, EqualityComparer<int>.Default))); Value("zip-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("zip-sequenceequal", () => Show(a.Zip(b, (x, y) => T("zs", x + y)).SequenceEqual(new[] { 4, 1, 3 }))); Value("zip-sequenceequal-log", TakeLog()); // fallback
    }
}
