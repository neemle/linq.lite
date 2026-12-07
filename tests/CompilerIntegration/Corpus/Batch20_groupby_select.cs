#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (GroupBy, head groupby-select): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_groupby_select()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("groupby-select-count", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Count())); Value("groupby-select-count-log", TakeLog()); // fallback
        Outcome("groupby-select-count-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Count(v => T("p", v) > 2))); Value("groupby-select-count-pred-log", TakeLog());
        Outcome("groupby-select-longcount", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).LongCount())); Value("groupby-select-longcount-log", TakeLog()); // fallback
        Outcome("groupby-select-any", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Any())); Value("groupby-select-any-log", TakeLog()); // fallback
        Outcome("groupby-select-any-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Any(v => T("p", v) > 3))); Value("groupby-select-any-pred-log", TakeLog());
        Outcome("groupby-select-all", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).All(v => T("p", v) > 0))); Value("groupby-select-all-log", TakeLog());
        Outcome("groupby-select-first", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).First())); Value("groupby-select-first-log", TakeLog());
        Outcome("groupby-select-first-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).First(v => T("p", v) > 3))); Value("groupby-select-first-pred-log", TakeLog());
        Outcome("groupby-select-firstordefault", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).FirstOrDefault())); Value("groupby-select-firstordefault-log", TakeLog());
        Outcome("groupby-select-last", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Last())); Value("groupby-select-last-log", TakeLog()); // fallback
        Outcome("groupby-select-single-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Single(v => T("p", v) > 0))); Value("groupby-select-single-pred-log", TakeLog());
        Outcome("groupby-select-elementat", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ElementAt(2))); Value("groupby-select-elementat-log", TakeLog()); // fallback
        Outcome("groupby-select-contains", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Contains(14))); Value("groupby-select-contains-log", TakeLog());
        Outcome("groupby-select-sum", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Sum())); Value("groupby-select-sum-log", TakeLog());
        Outcome("groupby-select-sum-selector", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Sum(v => T("sel", v)))); Value("groupby-select-sum-selector-log", TakeLog());
        Outcome("groupby-select-max", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Max())); Value("groupby-select-max-log", TakeLog());
        Outcome("groupby-select-min-selector", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Min(v => T("sel", v)))); Value("groupby-select-min-selector-log", TakeLog());
        Outcome("groupby-select-average-selector", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Average(v => T("sel", v)))); Value("groupby-select-average-selector-log", TakeLog());
        Outcome("groupby-select-aggregate", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Aggregate((s, v) => T("ag", s + v)))); Value("groupby-select-aggregate-log", TakeLog());
        Outcome("groupby-select-aggregate-seed", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("groupby-select-aggregate-seed-log", TakeLog());
        Outcome("groupby-select-aggregate-result", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("groupby-select-aggregate-result-log", TakeLog());
        Outcome("groupby-select-tohashset", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ToHashSet())); Value("groupby-select-tohashset-log", TakeLog());
        Outcome("groupby-select-todictionary", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ToDictionary(v => T("dk", v)))); Value("groupby-select-todictionary-log", TakeLog()); // fallback
        Outcome("groupby-select-toarray", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ToArray())); Value("groupby-select-toarray-log", TakeLog());
        Outcome("groupby-select-tolist", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ToList())); Value("groupby-select-tolist-log", TakeLog());
        Outcome("groupby-select-longcount-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).LongCount(v => T("p", v) > 2))); Value("groupby-select-longcount-pred-log", TakeLog());
        Outcome("groupby-select-firstordefault-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).FirstOrDefault(v => T("p", v) > 3))); Value("groupby-select-firstordefault-pred-log", TakeLog());
        Outcome("groupby-select-firstordefault-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).FirstOrDefault(-1))); Value("groupby-select-firstordefault-default-log", TakeLog());
        Outcome("groupby-select-firstordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("groupby-select-firstordefault-pred-default-log", TakeLog());
        Outcome("groupby-select-last-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Last(v => T("p", v) > 3))); Value("groupby-select-last-pred-log", TakeLog()); // fallback
        Outcome("groupby-select-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).LastOrDefault())); Value("groupby-select-lastordefault-log", TakeLog()); // fallback
        Outcome("groupby-select-lastordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).LastOrDefault(v => T("p", v) > 100, -1))); Value("groupby-select-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("groupby-select-single", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Single())); Value("groupby-select-single-log", TakeLog());
        Outcome("groupby-select-singleordefault", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).SingleOrDefault())); Value("groupby-select-singleordefault-log", TakeLog());
        Outcome("groupby-select-singleordefault-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).SingleOrDefault(v => T("p", v) == 14))); Value("groupby-select-singleordefault-pred-log", TakeLog());
        Outcome("groupby-select-singleordefault-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).SingleOrDefault(-1))); Value("groupby-select-singleordefault-default-log", TakeLog());
        Outcome("groupby-select-singleordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("groupby-select-singleordefault-pred-default-log", TakeLog());
        Outcome("groupby-select-elementatordefault", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ElementAtOrDefault(20))); Value("groupby-select-elementatordefault-log", TakeLog()); // fallback
        Outcome("groupby-select-max-selector", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Max(v => T("sel", v)))); Value("groupby-select-max-selector-log", TakeLog());
        Outcome("groupby-select-min", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Min())); Value("groupby-select-min-log", TakeLog());
        Outcome("groupby-select-average", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Average())); Value("groupby-select-average-log", TakeLog());
        Outcome("groupby-select-minby", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).MinBy(v => T("mk", v % 3)))); Value("groupby-select-minby-log", TakeLog());
        Outcome("groupby-select-maxby", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).MaxBy(v => T("mk", v % 3)))); Value("groupby-select-maxby-log", TakeLog());
        Outcome("groupby-select-todictionary-element", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("groupby-select-todictionary-element-log", TakeLog()); // fallback
        Outcome("groupby-select-tohashset-comparer", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ToHashSet(tc))); Value("groupby-select-tohashset-comparer-log", TakeLog());
        Outcome("groupby-select-tohashset-comparer-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ToHashSet(EqualityComparer<int>.Default))); Value("groupby-select-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-select-contains-comparer", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Contains(14, tc))); Value("groupby-select-contains-comparer-log", TakeLog());
        Outcome("groupby-select-contains-comparer-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).Contains(14, EqualityComparer<int>.Default))); Value("groupby-select-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-select-sequenceequal", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).SequenceEqual(new[] { 4, 1, 3 }))); Value("groupby-select-sequenceequal-log", TakeLog()); // fallback
    }
}
