#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Join family, head join-enumerable): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_join_enumerable()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("join-enumerable-count", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count())); Value("join-enumerable-count-log", TakeLog());
        Outcome("join-enumerable-count-pred", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count(v => T("p", v) > 2))); Value("join-enumerable-count-pred-log", TakeLog());
        Outcome("join-enumerable-longcount", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount())); Value("join-enumerable-longcount-log", TakeLog());
        Outcome("join-enumerable-any", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any())); Value("join-enumerable-any-log", TakeLog());
        Outcome("join-enumerable-any-pred", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Any(v => T("p", v) > 3))); Value("join-enumerable-any-pred-log", TakeLog());
        Outcome("join-enumerable-all", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).All(v => T("p", v) > 0))); Value("join-enumerable-all-log", TakeLog());
        Outcome("join-enumerable-first", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First())); Value("join-enumerable-first-log", TakeLog());
        Outcome("join-enumerable-first-pred", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First(v => T("p", v) > 3))); Value("join-enumerable-first-pred-log", TakeLog());
        Outcome("join-enumerable-firstordefault", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault())); Value("join-enumerable-firstordefault-log", TakeLog());
        Outcome("join-enumerable-last", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last())); Value("join-enumerable-last-log", TakeLog());
        Outcome("join-enumerable-single-pred", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single(v => T("p", v) > 0))); Value("join-enumerable-single-pred-log", TakeLog());
        Outcome("join-enumerable-elementat", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAt(2))); Value("join-enumerable-elementat-log", TakeLog());
        Outcome("join-enumerable-contains", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14))); Value("join-enumerable-contains-log", TakeLog());
        Outcome("join-enumerable-sum", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum())); Value("join-enumerable-sum-log", TakeLog());
        Outcome("join-enumerable-sum-selector", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Sum(v => T("sel", v)))); Value("join-enumerable-sum-selector-log", TakeLog());
        Outcome("join-enumerable-max", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max())); Value("join-enumerable-max-log", TakeLog());
        Outcome("join-enumerable-min-selector", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min(v => T("sel", v)))); Value("join-enumerable-min-selector-log", TakeLog());
        Outcome("join-enumerable-average-selector", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average(v => T("sel", v)))); Value("join-enumerable-average-selector-log", TakeLog());
        Outcome("join-enumerable-aggregate", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate((s, v) => T("ag", s + v)))); Value("join-enumerable-aggregate-log", TakeLog());
        Outcome("join-enumerable-aggregate-seed", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("join-enumerable-aggregate-seed-log", TakeLog());
        Outcome("join-enumerable-aggregate-result", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("join-enumerable-aggregate-result-log", TakeLog());
        Outcome("join-enumerable-tohashset", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet())); Value("join-enumerable-tohashset-log", TakeLog());
        Outcome("join-enumerable-todictionary", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v)))); Value("join-enumerable-todictionary-log", TakeLog());
        Outcome("join-enumerable-toarray", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("join-enumerable-toarray-log", TakeLog());
        Outcome("join-enumerable-tolist", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToList())); Value("join-enumerable-tolist-log", TakeLog());
        Outcome("join-enumerable-longcount-pred", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LongCount(v => T("p", v) > 2))); Value("join-enumerable-longcount-pred-log", TakeLog());
        Outcome("join-enumerable-firstordefault-pred", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 3))); Value("join-enumerable-firstordefault-pred-log", TakeLog());
        Outcome("join-enumerable-firstordefault-default", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(-1))); Value("join-enumerable-firstordefault-default-log", TakeLog());
        Outcome("join-enumerable-firstordefault-pred-default", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("join-enumerable-firstordefault-pred-default-log", TakeLog());
        Outcome("join-enumerable-last-pred", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Last(v => T("p", v) > 3))); Value("join-enumerable-last-pred-log", TakeLog());
        Outcome("join-enumerable-lastordefault", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault())); Value("join-enumerable-lastordefault-log", TakeLog());
        Outcome("join-enumerable-lastordefault-pred-default", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).LastOrDefault(v => T("p", v) > 100, -1))); Value("join-enumerable-lastordefault-pred-default-log", TakeLog());
        Outcome("join-enumerable-single", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Single())); Value("join-enumerable-single-log", TakeLog());
        Outcome("join-enumerable-singleordefault", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault())); Value("join-enumerable-singleordefault-log", TakeLog());
        Outcome("join-enumerable-singleordefault-pred", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) == 14))); Value("join-enumerable-singleordefault-pred-log", TakeLog());
        Outcome("join-enumerable-singleordefault-default", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(-1))); Value("join-enumerable-singleordefault-default-log", TakeLog());
        Outcome("join-enumerable-singleordefault-pred-default", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("join-enumerable-singleordefault-pred-default-log", TakeLog());
        Outcome("join-enumerable-elementatordefault", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ElementAtOrDefault(20))); Value("join-enumerable-elementatordefault-log", TakeLog());
        Outcome("join-enumerable-max-selector", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Max(v => T("sel", v)))); Value("join-enumerable-max-selector-log", TakeLog());
        Outcome("join-enumerable-min", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Min())); Value("join-enumerable-min-log", TakeLog());
        Outcome("join-enumerable-average", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Average())); Value("join-enumerable-average-log", TakeLog());
        Outcome("join-enumerable-minby", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MinBy(v => T("mk", v % 3)))); Value("join-enumerable-minby-log", TakeLog());
        Outcome("join-enumerable-maxby", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).MaxBy(v => T("mk", v % 3)))); Value("join-enumerable-maxby-log", TakeLog());
        Outcome("join-enumerable-todictionary-element", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("join-enumerable-todictionary-element-log", TakeLog());
        Outcome("join-enumerable-tohashset-comparer", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(tc))); Value("join-enumerable-tohashset-comparer-log", TakeLog());
        Outcome("join-enumerable-tohashset-comparer-default", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToHashSet(EqualityComparer<int>.Default))); Value("join-enumerable-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("join-enumerable-contains-comparer", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, tc))); Value("join-enumerable-contains-comparer-log", TakeLog());
        Outcome("join-enumerable-contains-comparer-default", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Contains(14, EqualityComparer<int>.Default))); Value("join-enumerable-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("join-enumerable-sequenceequal", () => Show(ea.Join(eb, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SequenceEqual(new[] { 4, 1, 3 }))); Value("join-enumerable-sequenceequal-log", TakeLog()); // fallback
    }
}
