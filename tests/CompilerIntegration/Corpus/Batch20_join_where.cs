#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Join family, head join-where): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_join_where()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("join-where-count", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Count())); Value("join-where-count-log", TakeLog());
        Outcome("join-where-count-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Count(v => T("p", v) > 2))); Value("join-where-count-pred-log", TakeLog());
        Outcome("join-where-longcount", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).LongCount())); Value("join-where-longcount-log", TakeLog());
        Outcome("join-where-any", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Any())); Value("join-where-any-log", TakeLog());
        Outcome("join-where-any-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Any(v => T("p", v) > 3))); Value("join-where-any-pred-log", TakeLog());
        Outcome("join-where-all", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).All(v => T("p", v) > 0))); Value("join-where-all-log", TakeLog());
        Outcome("join-where-first", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).First())); Value("join-where-first-log", TakeLog());
        Outcome("join-where-first-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).First(v => T("p", v) > 3))); Value("join-where-first-pred-log", TakeLog());
        Outcome("join-where-firstordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).FirstOrDefault())); Value("join-where-firstordefault-log", TakeLog());
        Outcome("join-where-last", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Last())); Value("join-where-last-log", TakeLog());
        Outcome("join-where-single-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Single(v => T("p", v) > 0))); Value("join-where-single-pred-log", TakeLog());
        Outcome("join-where-elementat", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).ElementAt(2))); Value("join-where-elementat-log", TakeLog());
        Outcome("join-where-contains", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Contains(14))); Value("join-where-contains-log", TakeLog());
        Outcome("join-where-sum", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Sum())); Value("join-where-sum-log", TakeLog());
        Outcome("join-where-sum-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Sum(v => T("sel", v)))); Value("join-where-sum-selector-log", TakeLog());
        Outcome("join-where-max", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Max())); Value("join-where-max-log", TakeLog());
        Outcome("join-where-min-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Min(v => T("sel", v)))); Value("join-where-min-selector-log", TakeLog());
        Outcome("join-where-average-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Average(v => T("sel", v)))); Value("join-where-average-selector-log", TakeLog());
        Outcome("join-where-aggregate", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Aggregate((s, v) => T("ag", s + v)))); Value("join-where-aggregate-log", TakeLog());
        Outcome("join-where-aggregate-seed", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Aggregate(0, (s, v) => T("ag", s + v)))); Value("join-where-aggregate-seed-log", TakeLog());
        Outcome("join-where-aggregate-result", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("join-where-aggregate-result-log", TakeLog());
        Outcome("join-where-tohashset", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).ToHashSet())); Value("join-where-tohashset-log", TakeLog());
        Outcome("join-where-todictionary", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).ToDictionary(v => T("dk", v)))); Value("join-where-todictionary-log", TakeLog());
        Outcome("join-where-toarray", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).ToArray())); Value("join-where-toarray-log", TakeLog());
        Outcome("join-where-tolist", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).ToList())); Value("join-where-tolist-log", TakeLog());
        Outcome("join-where-longcount-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).LongCount(v => T("p", v) > 2))); Value("join-where-longcount-pred-log", TakeLog());
        Outcome("join-where-firstordefault-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).FirstOrDefault(v => T("p", v) > 3))); Value("join-where-firstordefault-pred-log", TakeLog());
        Outcome("join-where-firstordefault-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).FirstOrDefault(-1))); Value("join-where-firstordefault-default-log", TakeLog());
        Outcome("join-where-firstordefault-pred-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).FirstOrDefault(v => T("p", v) > 100, -1))); Value("join-where-firstordefault-pred-default-log", TakeLog());
        Outcome("join-where-last-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Last(v => T("p", v) > 3))); Value("join-where-last-pred-log", TakeLog());
        Outcome("join-where-lastordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).LastOrDefault())); Value("join-where-lastordefault-log", TakeLog());
        Outcome("join-where-lastordefault-pred-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).LastOrDefault(v => T("p", v) > 100, -1))); Value("join-where-lastordefault-pred-default-log", TakeLog());
        Outcome("join-where-single", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Single())); Value("join-where-single-log", TakeLog());
        Outcome("join-where-singleordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).SingleOrDefault())); Value("join-where-singleordefault-log", TakeLog());
        Outcome("join-where-singleordefault-pred", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).SingleOrDefault(v => T("p", v) == 14))); Value("join-where-singleordefault-pred-log", TakeLog());
        Outcome("join-where-singleordefault-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).SingleOrDefault(-1))); Value("join-where-singleordefault-default-log", TakeLog());
        Outcome("join-where-singleordefault-pred-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).SingleOrDefault(v => T("p", v) > 100, -1))); Value("join-where-singleordefault-pred-default-log", TakeLog());
        Outcome("join-where-elementatordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).ElementAtOrDefault(20))); Value("join-where-elementatordefault-log", TakeLog());
        Outcome("join-where-max-selector", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Max(v => T("sel", v)))); Value("join-where-max-selector-log", TakeLog());
        Outcome("join-where-min", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Min())); Value("join-where-min-log", TakeLog());
        Outcome("join-where-average", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Average())); Value("join-where-average-log", TakeLog());
        Outcome("join-where-minby", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).MinBy(v => T("mk", v % 3)))); Value("join-where-minby-log", TakeLog());
        Outcome("join-where-maxby", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).MaxBy(v => T("mk", v % 3)))); Value("join-where-maxby-log", TakeLog());
        Outcome("join-where-todictionary-element", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("join-where-todictionary-element-log", TakeLog());
        Outcome("join-where-tohashset-comparer", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).ToHashSet(tc))); Value("join-where-tohashset-comparer-log", TakeLog());
        Outcome("join-where-tohashset-comparer-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).ToHashSet(EqualityComparer<int>.Default))); Value("join-where-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("join-where-contains-comparer", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Contains(14, tc))); Value("join-where-contains-comparer-log", TakeLog());
        Outcome("join-where-contains-comparer-default", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Contains(14, EqualityComparer<int>.Default))); Value("join-where-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("join-where-sequenceequal", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).SequenceEqual(new[] { 4, 1, 3 }))); Value("join-where-sequenceequal-log", TakeLog()); // fallback
    }
}
