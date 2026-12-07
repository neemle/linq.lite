#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (GroupBy, head groupby-list): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_groupby_list()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("groupby-list-count", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Count())); Value("groupby-list-count-log", TakeLog()); // fallback
        Outcome("groupby-list-count-pred", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Count(v => T("p", v) > 2))); Value("groupby-list-count-pred-log", TakeLog());
        Outcome("groupby-list-longcount", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).LongCount())); Value("groupby-list-longcount-log", TakeLog()); // fallback
        Outcome("groupby-list-any", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Any())); Value("groupby-list-any-log", TakeLog()); // fallback
        Outcome("groupby-list-any-pred", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Any(v => T("p", v) > 3))); Value("groupby-list-any-pred-log", TakeLog());
        Outcome("groupby-list-all", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).All(v => T("p", v) > 0))); Value("groupby-list-all-log", TakeLog());
        Outcome("groupby-list-first", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).First())); Value("groupby-list-first-log", TakeLog());
        Outcome("groupby-list-first-pred", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).First(v => T("p", v) > 3))); Value("groupby-list-first-pred-log", TakeLog());
        Outcome("groupby-list-firstordefault", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).FirstOrDefault())); Value("groupby-list-firstordefault-log", TakeLog());
        Outcome("groupby-list-last", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Last())); Value("groupby-list-last-log", TakeLog()); // fallback
        Outcome("groupby-list-single-pred", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Single(v => T("p", v) > 0))); Value("groupby-list-single-pred-log", TakeLog());
        Outcome("groupby-list-elementat", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ElementAt(2))); Value("groupby-list-elementat-log", TakeLog()); // fallback
        Outcome("groupby-list-contains", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Contains(14))); Value("groupby-list-contains-log", TakeLog());
        Outcome("groupby-list-sum", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Sum())); Value("groupby-list-sum-log", TakeLog());
        Outcome("groupby-list-sum-selector", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Sum(v => T("sel", v)))); Value("groupby-list-sum-selector-log", TakeLog());
        Outcome("groupby-list-max", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Max())); Value("groupby-list-max-log", TakeLog());
        Outcome("groupby-list-min-selector", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Min(v => T("sel", v)))); Value("groupby-list-min-selector-log", TakeLog());
        Outcome("groupby-list-average-selector", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Average(v => T("sel", v)))); Value("groupby-list-average-selector-log", TakeLog());
        Outcome("groupby-list-aggregate", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Aggregate((s, v) => T("ag", s + v)))); Value("groupby-list-aggregate-log", TakeLog());
        Outcome("groupby-list-aggregate-seed", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("groupby-list-aggregate-seed-log", TakeLog());
        Outcome("groupby-list-aggregate-result", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("groupby-list-aggregate-result-log", TakeLog());
        Outcome("groupby-list-tohashset", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ToHashSet())); Value("groupby-list-tohashset-log", TakeLog());
        Outcome("groupby-list-todictionary", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ToDictionary(v => T("dk", v)))); Value("groupby-list-todictionary-log", TakeLog()); // fallback
        Outcome("groupby-list-toarray", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ToArray())); Value("groupby-list-toarray-log", TakeLog());
        Outcome("groupby-list-tolist", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ToList())); Value("groupby-list-tolist-log", TakeLog());
        Outcome("groupby-list-longcount-pred", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).LongCount(v => T("p", v) > 2))); Value("groupby-list-longcount-pred-log", TakeLog());
        Outcome("groupby-list-firstordefault-pred", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).FirstOrDefault(v => T("p", v) > 3))); Value("groupby-list-firstordefault-pred-log", TakeLog());
        Outcome("groupby-list-firstordefault-default", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).FirstOrDefault(-1))); Value("groupby-list-firstordefault-default-log", TakeLog());
        Outcome("groupby-list-firstordefault-pred-default", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("groupby-list-firstordefault-pred-default-log", TakeLog());
        Outcome("groupby-list-last-pred", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Last(v => T("p", v) > 3))); Value("groupby-list-last-pred-log", TakeLog()); // fallback
        Outcome("groupby-list-lastordefault", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).LastOrDefault())); Value("groupby-list-lastordefault-log", TakeLog()); // fallback
        Outcome("groupby-list-lastordefault-pred-default", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).LastOrDefault(v => T("p", v) > 100, -1))); Value("groupby-list-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("groupby-list-single", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Single())); Value("groupby-list-single-log", TakeLog());
        Outcome("groupby-list-singleordefault", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).SingleOrDefault())); Value("groupby-list-singleordefault-log", TakeLog());
        Outcome("groupby-list-singleordefault-pred", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).SingleOrDefault(v => T("p", v) == 14))); Value("groupby-list-singleordefault-pred-log", TakeLog());
        Outcome("groupby-list-singleordefault-default", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).SingleOrDefault(-1))); Value("groupby-list-singleordefault-default-log", TakeLog());
        Outcome("groupby-list-singleordefault-pred-default", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("groupby-list-singleordefault-pred-default-log", TakeLog());
        Outcome("groupby-list-elementatordefault", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ElementAtOrDefault(20))); Value("groupby-list-elementatordefault-log", TakeLog()); // fallback
        Outcome("groupby-list-max-selector", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Max(v => T("sel", v)))); Value("groupby-list-max-selector-log", TakeLog());
        Outcome("groupby-list-min", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Min())); Value("groupby-list-min-log", TakeLog());
        Outcome("groupby-list-average", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Average())); Value("groupby-list-average-log", TakeLog());
        Outcome("groupby-list-minby", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).MinBy(v => T("mk", v % 3)))); Value("groupby-list-minby-log", TakeLog());
        Outcome("groupby-list-maxby", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).MaxBy(v => T("mk", v % 3)))); Value("groupby-list-maxby-log", TakeLog());
        Outcome("groupby-list-todictionary-element", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("groupby-list-todictionary-element-log", TakeLog()); // fallback
        Outcome("groupby-list-tohashset-comparer", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ToHashSet(tc))); Value("groupby-list-tohashset-comparer-log", TakeLog());
        Outcome("groupby-list-tohashset-comparer-default", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ToHashSet(EqualityComparer<int>.Default))); Value("groupby-list-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-list-contains-comparer", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Contains(14, tc))); Value("groupby-list-contains-comparer-log", TakeLog());
        Outcome("groupby-list-contains-comparer-default", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Contains(14, EqualityComparer<int>.Default))); Value("groupby-list-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-list-sequenceequal", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).SequenceEqual(new[] { 4, 1, 3 }))); Value("groupby-list-sequenceequal-log", TakeLog()); // fallback
    }
}
