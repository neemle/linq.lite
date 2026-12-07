#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (GroupBy, head groupby-empty-result): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_groupby_empty_result()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("groupby-empty-result-count", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Count())); Value("groupby-empty-result-count-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-count-pred", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Count(v => T("p", v) > 2))); Value("groupby-empty-result-count-pred-log", TakeLog());
        Outcome("groupby-empty-result-longcount", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).LongCount())); Value("groupby-empty-result-longcount-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-any", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Any())); Value("groupby-empty-result-any-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-any-pred", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Any(v => T("p", v) > 3))); Value("groupby-empty-result-any-pred-log", TakeLog());
        Outcome("groupby-empty-result-all", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).All(v => T("p", v) > 0))); Value("groupby-empty-result-all-log", TakeLog());
        Outcome("groupby-empty-result-first", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).First())); Value("groupby-empty-result-first-log", TakeLog());
        Outcome("groupby-empty-result-first-pred", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).First(v => T("p", v) > 3))); Value("groupby-empty-result-first-pred-log", TakeLog());
        Outcome("groupby-empty-result-firstordefault", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).FirstOrDefault())); Value("groupby-empty-result-firstordefault-log", TakeLog());
        Outcome("groupby-empty-result-last", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Last())); Value("groupby-empty-result-last-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-single-pred", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Single(v => T("p", v) > 0))); Value("groupby-empty-result-single-pred-log", TakeLog());
        Outcome("groupby-empty-result-elementat", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).ElementAt(2))); Value("groupby-empty-result-elementat-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-contains", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Contains(14))); Value("groupby-empty-result-contains-log", TakeLog());
        Outcome("groupby-empty-result-sum", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Sum())); Value("groupby-empty-result-sum-log", TakeLog());
        Outcome("groupby-empty-result-sum-selector", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Sum(v => T("sel", v)))); Value("groupby-empty-result-sum-selector-log", TakeLog());
        Outcome("groupby-empty-result-max", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Max())); Value("groupby-empty-result-max-log", TakeLog());
        Outcome("groupby-empty-result-min-selector", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Min(v => T("sel", v)))); Value("groupby-empty-result-min-selector-log", TakeLog());
        Outcome("groupby-empty-result-average-selector", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Average(v => T("sel", v)))); Value("groupby-empty-result-average-selector-log", TakeLog());
        Outcome("groupby-empty-result-aggregate", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Aggregate((s, v) => T("ag", s + v)))); Value("groupby-empty-result-aggregate-log", TakeLog());
        Outcome("groupby-empty-result-aggregate-seed", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("groupby-empty-result-aggregate-seed-log", TakeLog());
        Outcome("groupby-empty-result-aggregate-result", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("groupby-empty-result-aggregate-result-log", TakeLog());
        Outcome("groupby-empty-result-tohashset", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).ToHashSet())); Value("groupby-empty-result-tohashset-log", TakeLog());
        Outcome("groupby-empty-result-todictionary", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).ToDictionary(v => T("dk", v)))); Value("groupby-empty-result-todictionary-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-toarray", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).ToArray())); Value("groupby-empty-result-toarray-log", TakeLog());
        Outcome("groupby-empty-result-tolist", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).ToList())); Value("groupby-empty-result-tolist-log", TakeLog());
        Outcome("groupby-empty-result-longcount-pred", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).LongCount(v => T("p", v) > 2))); Value("groupby-empty-result-longcount-pred-log", TakeLog());
        Outcome("groupby-empty-result-firstordefault-pred", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).FirstOrDefault(v => T("p", v) > 3))); Value("groupby-empty-result-firstordefault-pred-log", TakeLog());
        Outcome("groupby-empty-result-firstordefault-default", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).FirstOrDefault(-1))); Value("groupby-empty-result-firstordefault-default-log", TakeLog());
        Outcome("groupby-empty-result-firstordefault-pred-default", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("groupby-empty-result-firstordefault-pred-default-log", TakeLog());
        Outcome("groupby-empty-result-last-pred", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Last(v => T("p", v) > 3))); Value("groupby-empty-result-last-pred-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-lastordefault", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).LastOrDefault())); Value("groupby-empty-result-lastordefault-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-lastordefault-pred-default", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).LastOrDefault(v => T("p", v) > 100, -1))); Value("groupby-empty-result-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-single", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Single())); Value("groupby-empty-result-single-log", TakeLog());
        Outcome("groupby-empty-result-singleordefault", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).SingleOrDefault())); Value("groupby-empty-result-singleordefault-log", TakeLog());
        Outcome("groupby-empty-result-singleordefault-pred", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).SingleOrDefault(v => T("p", v) == 14))); Value("groupby-empty-result-singleordefault-pred-log", TakeLog());
        Outcome("groupby-empty-result-singleordefault-default", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).SingleOrDefault(-1))); Value("groupby-empty-result-singleordefault-default-log", TakeLog());
        Outcome("groupby-empty-result-singleordefault-pred-default", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("groupby-empty-result-singleordefault-pred-default-log", TakeLog());
        Outcome("groupby-empty-result-elementatordefault", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).ElementAtOrDefault(20))); Value("groupby-empty-result-elementatordefault-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-max-selector", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Max(v => T("sel", v)))); Value("groupby-empty-result-max-selector-log", TakeLog());
        Outcome("groupby-empty-result-min", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Min())); Value("groupby-empty-result-min-log", TakeLog());
        Outcome("groupby-empty-result-average", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Average())); Value("groupby-empty-result-average-log", TakeLog());
        Outcome("groupby-empty-result-minby", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).MinBy(v => T("mk", v % 3)))); Value("groupby-empty-result-minby-log", TakeLog());
        Outcome("groupby-empty-result-maxby", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).MaxBy(v => T("mk", v % 3)))); Value("groupby-empty-result-maxby-log", TakeLog());
        Outcome("groupby-empty-result-todictionary-element", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("groupby-empty-result-todictionary-element-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-tohashset-comparer", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).ToHashSet(tc))); Value("groupby-empty-result-tohashset-comparer-log", TakeLog());
        Outcome("groupby-empty-result-tohashset-comparer-default", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).ToHashSet(EqualityComparer<int>.Default))); Value("groupby-empty-result-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-contains-comparer", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Contains(14, tc))); Value("groupby-empty-result-contains-comparer-log", TakeLog());
        Outcome("groupby-empty-result-contains-comparer-default", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Contains(14, EqualityComparer<int>.Default))); Value("groupby-empty-result-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-empty-result-sequenceequal", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).SequenceEqual(new[] { 4, 1, 3 }))); Value("groupby-empty-result-sequenceequal-log", TakeLog()); // fallback
    }
}
