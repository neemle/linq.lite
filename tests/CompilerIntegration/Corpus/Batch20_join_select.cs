#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Join family, head join-select): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_join_select()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("join-select-count", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Count())); Value("join-select-count-log", TakeLog()); // fallback
        Outcome("join-select-count-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Count(v => T("p", v) > 2))); Value("join-select-count-pred-log", TakeLog());
        Outcome("join-select-longcount", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).LongCount())); Value("join-select-longcount-log", TakeLog()); // fallback
        Outcome("join-select-any", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Any())); Value("join-select-any-log", TakeLog()); // fallback
        Outcome("join-select-any-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Any(v => T("p", v) > 3))); Value("join-select-any-pred-log", TakeLog());
        Outcome("join-select-all", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).All(v => T("p", v) > 0))); Value("join-select-all-log", TakeLog());
        Outcome("join-select-first", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).First())); Value("join-select-first-log", TakeLog());
        Outcome("join-select-first-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).First(v => T("p", v) > 3))); Value("join-select-first-pred-log", TakeLog());
        Outcome("join-select-firstordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).FirstOrDefault())); Value("join-select-firstordefault-log", TakeLog());
        Outcome("join-select-last", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Last())); Value("join-select-last-log", TakeLog()); // fallback
        Outcome("join-select-single-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Single(v => T("p", v) > 0))); Value("join-select-single-pred-log", TakeLog());
        Outcome("join-select-elementat", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ElementAt(2))); Value("join-select-elementat-log", TakeLog()); // fallback
        Outcome("join-select-contains", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Contains(14))); Value("join-select-contains-log", TakeLog());
        Outcome("join-select-sum", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Sum())); Value("join-select-sum-log", TakeLog());
        Outcome("join-select-sum-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Sum(v => T("sel", v)))); Value("join-select-sum-selector-log", TakeLog());
        Outcome("join-select-max", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Max())); Value("join-select-max-log", TakeLog());
        Outcome("join-select-min-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Min(v => T("sel", v)))); Value("join-select-min-selector-log", TakeLog());
        Outcome("join-select-average-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Average(v => T("sel", v)))); Value("join-select-average-selector-log", TakeLog());
        Outcome("join-select-aggregate", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Aggregate((s, v) => T("ag", s + v)))); Value("join-select-aggregate-log", TakeLog());
        Outcome("join-select-aggregate-seed", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("join-select-aggregate-seed-log", TakeLog());
        Outcome("join-select-aggregate-result", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("join-select-aggregate-result-log", TakeLog());
        Outcome("join-select-tohashset", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ToHashSet())); Value("join-select-tohashset-log", TakeLog());
        Outcome("join-select-todictionary", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ToDictionary(v => T("dk", v)))); Value("join-select-todictionary-log", TakeLog()); // fallback
        Outcome("join-select-toarray", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ToArray())); Value("join-select-toarray-log", TakeLog());
        Outcome("join-select-tolist", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ToList())); Value("join-select-tolist-log", TakeLog());
        Outcome("join-select-longcount-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).LongCount(v => T("p", v) > 2))); Value("join-select-longcount-pred-log", TakeLog());
        Outcome("join-select-firstordefault-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).FirstOrDefault(v => T("p", v) > 3))); Value("join-select-firstordefault-pred-log", TakeLog());
        Outcome("join-select-firstordefault-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).FirstOrDefault(-1))); Value("join-select-firstordefault-default-log", TakeLog());
        Outcome("join-select-firstordefault-pred-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("join-select-firstordefault-pred-default-log", TakeLog());
        Outcome("join-select-last-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Last(v => T("p", v) > 3))); Value("join-select-last-pred-log", TakeLog()); // fallback
        Outcome("join-select-lastordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).LastOrDefault())); Value("join-select-lastordefault-log", TakeLog()); // fallback
        Outcome("join-select-lastordefault-pred-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).LastOrDefault(v => T("p", v) > 100, -1))); Value("join-select-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("join-select-single", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Single())); Value("join-select-single-log", TakeLog());
        Outcome("join-select-singleordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).SingleOrDefault())); Value("join-select-singleordefault-log", TakeLog());
        Outcome("join-select-singleordefault-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).SingleOrDefault(v => T("p", v) == 14))); Value("join-select-singleordefault-pred-log", TakeLog());
        Outcome("join-select-singleordefault-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).SingleOrDefault(-1))); Value("join-select-singleordefault-default-log", TakeLog());
        Outcome("join-select-singleordefault-pred-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("join-select-singleordefault-pred-default-log", TakeLog());
        Outcome("join-select-elementatordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ElementAtOrDefault(20))); Value("join-select-elementatordefault-log", TakeLog()); // fallback
        Outcome("join-select-max-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Max(v => T("sel", v)))); Value("join-select-max-selector-log", TakeLog());
        Outcome("join-select-min", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Min())); Value("join-select-min-log", TakeLog());
        Outcome("join-select-average", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Average())); Value("join-select-average-log", TakeLog());
        Outcome("join-select-minby", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).MinBy(v => T("mk", v % 3)))); Value("join-select-minby-log", TakeLog());
        Outcome("join-select-maxby", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).MaxBy(v => T("mk", v % 3)))); Value("join-select-maxby-log", TakeLog());
        Outcome("join-select-todictionary-element", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("join-select-todictionary-element-log", TakeLog()); // fallback
        Outcome("join-select-tohashset-comparer", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ToHashSet(tc))); Value("join-select-tohashset-comparer-log", TakeLog());
        Outcome("join-select-tohashset-comparer-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ToHashSet(EqualityComparer<int>.Default))); Value("join-select-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("join-select-contains-comparer", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Contains(14, tc))); Value("join-select-contains-comparer-log", TakeLog());
        Outcome("join-select-contains-comparer-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Contains(14, EqualityComparer<int>.Default))); Value("join-select-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("join-select-sequenceequal", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).SequenceEqual(new[] { 4, 1, 3 }))); Value("join-select-sequenceequal-log", TakeLog()); // fallback
    }
}
