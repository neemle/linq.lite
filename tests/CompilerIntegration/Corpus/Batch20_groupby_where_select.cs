#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (GroupBy, head groupby-where-select): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_groupby_where_select()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("groupby-where-select-count", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Count())); Value("groupby-where-select-count-log", TakeLog()); // fallback
        Outcome("groupby-where-select-count-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Count(v => T("p", v) > 2))); Value("groupby-where-select-count-pred-log", TakeLog());
        Outcome("groupby-where-select-longcount", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).LongCount())); Value("groupby-where-select-longcount-log", TakeLog()); // fallback
        Outcome("groupby-where-select-any", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Any())); Value("groupby-where-select-any-log", TakeLog()); // fallback
        Outcome("groupby-where-select-any-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Any(v => T("p", v) > 3))); Value("groupby-where-select-any-pred-log", TakeLog());
        Outcome("groupby-where-select-all", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).All(v => T("p", v) > 0))); Value("groupby-where-select-all-log", TakeLog());
        Outcome("groupby-where-select-first", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).First())); Value("groupby-where-select-first-log", TakeLog());
        Outcome("groupby-where-select-first-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).First(v => T("p", v) > 3))); Value("groupby-where-select-first-pred-log", TakeLog());
        Outcome("groupby-where-select-firstordefault", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).FirstOrDefault())); Value("groupby-where-select-firstordefault-log", TakeLog());
        Outcome("groupby-where-select-last", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Last())); Value("groupby-where-select-last-log", TakeLog()); // fallback
        Outcome("groupby-where-select-single-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Single(v => T("p", v) > 0))); Value("groupby-where-select-single-pred-log", TakeLog());
        Outcome("groupby-where-select-elementat", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).ElementAt(2))); Value("groupby-where-select-elementat-log", TakeLog()); // fallback
        Outcome("groupby-where-select-contains", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Contains(14))); Value("groupby-where-select-contains-log", TakeLog());
        Outcome("groupby-where-select-sum", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Sum())); Value("groupby-where-select-sum-log", TakeLog());
        Outcome("groupby-where-select-sum-selector", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Sum(v => T("sel", v)))); Value("groupby-where-select-sum-selector-log", TakeLog());
        Outcome("groupby-where-select-max", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Max())); Value("groupby-where-select-max-log", TakeLog());
        Outcome("groupby-where-select-min-selector", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Min(v => T("sel", v)))); Value("groupby-where-select-min-selector-log", TakeLog());
        Outcome("groupby-where-select-average-selector", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Average(v => T("sel", v)))); Value("groupby-where-select-average-selector-log", TakeLog());
        Outcome("groupby-where-select-aggregate", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Aggregate((s, v) => T("ag", s + v)))); Value("groupby-where-select-aggregate-log", TakeLog());
        Outcome("groupby-where-select-aggregate-seed", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("groupby-where-select-aggregate-seed-log", TakeLog());
        Outcome("groupby-where-select-aggregate-result", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("groupby-where-select-aggregate-result-log", TakeLog());
        Outcome("groupby-where-select-tohashset", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).ToHashSet())); Value("groupby-where-select-tohashset-log", TakeLog());
        Outcome("groupby-where-select-todictionary", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).ToDictionary(v => T("dk", v)))); Value("groupby-where-select-todictionary-log", TakeLog()); // fallback
        Outcome("groupby-where-select-toarray", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).ToArray())); Value("groupby-where-select-toarray-log", TakeLog());
        Outcome("groupby-where-select-tolist", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).ToList())); Value("groupby-where-select-tolist-log", TakeLog());
        Outcome("groupby-where-select-longcount-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).LongCount(v => T("p", v) > 2))); Value("groupby-where-select-longcount-pred-log", TakeLog());
        Outcome("groupby-where-select-firstordefault-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).FirstOrDefault(v => T("p", v) > 3))); Value("groupby-where-select-firstordefault-pred-log", TakeLog());
        Outcome("groupby-where-select-firstordefault-default", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).FirstOrDefault(-1))); Value("groupby-where-select-firstordefault-default-log", TakeLog());
        Outcome("groupby-where-select-firstordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("groupby-where-select-firstordefault-pred-default-log", TakeLog());
        Outcome("groupby-where-select-last-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Last(v => T("p", v) > 3))); Value("groupby-where-select-last-pred-log", TakeLog()); // fallback
        Outcome("groupby-where-select-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).LastOrDefault())); Value("groupby-where-select-lastordefault-log", TakeLog()); // fallback
        Outcome("groupby-where-select-lastordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).LastOrDefault(v => T("p", v) > 100, -1))); Value("groupby-where-select-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("groupby-where-select-single", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Single())); Value("groupby-where-select-single-log", TakeLog());
        Outcome("groupby-where-select-singleordefault", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).SingleOrDefault())); Value("groupby-where-select-singleordefault-log", TakeLog());
        Outcome("groupby-where-select-singleordefault-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).SingleOrDefault(v => T("p", v) == 14))); Value("groupby-where-select-singleordefault-pred-log", TakeLog());
        Outcome("groupby-where-select-singleordefault-default", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).SingleOrDefault(-1))); Value("groupby-where-select-singleordefault-default-log", TakeLog());
        Outcome("groupby-where-select-singleordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("groupby-where-select-singleordefault-pred-default-log", TakeLog());
        Outcome("groupby-where-select-elementatordefault", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).ElementAtOrDefault(20))); Value("groupby-where-select-elementatordefault-log", TakeLog()); // fallback
        Outcome("groupby-where-select-max-selector", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Max(v => T("sel", v)))); Value("groupby-where-select-max-selector-log", TakeLog());
        Outcome("groupby-where-select-min", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Min())); Value("groupby-where-select-min-log", TakeLog());
        Outcome("groupby-where-select-average", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Average())); Value("groupby-where-select-average-log", TakeLog());
        Outcome("groupby-where-select-minby", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).MinBy(v => T("mk", v % 3)))); Value("groupby-where-select-minby-log", TakeLog());
        Outcome("groupby-where-select-maxby", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).MaxBy(v => T("mk", v % 3)))); Value("groupby-where-select-maxby-log", TakeLog());
        Outcome("groupby-where-select-todictionary-element", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("groupby-where-select-todictionary-element-log", TakeLog()); // fallback
        Outcome("groupby-where-select-tohashset-comparer", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).ToHashSet(tc))); Value("groupby-where-select-tohashset-comparer-log", TakeLog());
        Outcome("groupby-where-select-tohashset-comparer-default", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).ToHashSet(EqualityComparer<int>.Default))); Value("groupby-where-select-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-where-select-contains-comparer", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Contains(14, tc))); Value("groupby-where-select-contains-comparer-log", TakeLog());
        Outcome("groupby-where-select-contains-comparer-default", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).Contains(14, EqualityComparer<int>.Default))); Value("groupby-where-select-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-where-select-sequenceequal", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => g.Key != 1).Select(g => T("sel", g.Key)).SequenceEqual(new[] { 4, 1, 3 }))); Value("groupby-where-select-sequenceequal-log", TakeLog()); // fallback
    }
}
