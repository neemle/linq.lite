#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (GroupBy, head groupby-result-noelement): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_groupby_result_noelement()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("groupby-result-noelement-count", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Count())); Value("groupby-result-noelement-count-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-count-pred", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Count(v => T("p", v) > 2))); Value("groupby-result-noelement-count-pred-log", TakeLog());
        Outcome("groupby-result-noelement-longcount", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).LongCount())); Value("groupby-result-noelement-longcount-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-any", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Any())); Value("groupby-result-noelement-any-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-any-pred", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Any(v => T("p", v) > 3))); Value("groupby-result-noelement-any-pred-log", TakeLog());
        Outcome("groupby-result-noelement-all", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).All(v => T("p", v) > 0))); Value("groupby-result-noelement-all-log", TakeLog());
        Outcome("groupby-result-noelement-first", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).First())); Value("groupby-result-noelement-first-log", TakeLog());
        Outcome("groupby-result-noelement-first-pred", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).First(v => T("p", v) > 3))); Value("groupby-result-noelement-first-pred-log", TakeLog());
        Outcome("groupby-result-noelement-firstordefault", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).FirstOrDefault())); Value("groupby-result-noelement-firstordefault-log", TakeLog());
        Outcome("groupby-result-noelement-last", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Last())); Value("groupby-result-noelement-last-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-single-pred", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Single(v => T("p", v) > 0))); Value("groupby-result-noelement-single-pred-log", TakeLog());
        Outcome("groupby-result-noelement-elementat", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ElementAt(2))); Value("groupby-result-noelement-elementat-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-contains", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Contains(14))); Value("groupby-result-noelement-contains-log", TakeLog());
        Outcome("groupby-result-noelement-sum", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Sum())); Value("groupby-result-noelement-sum-log", TakeLog());
        Outcome("groupby-result-noelement-sum-selector", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Sum(v => T("sel", v)))); Value("groupby-result-noelement-sum-selector-log", TakeLog());
        Outcome("groupby-result-noelement-max", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Max())); Value("groupby-result-noelement-max-log", TakeLog());
        Outcome("groupby-result-noelement-min-selector", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Min(v => T("sel", v)))); Value("groupby-result-noelement-min-selector-log", TakeLog());
        Outcome("groupby-result-noelement-average-selector", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Average(v => T("sel", v)))); Value("groupby-result-noelement-average-selector-log", TakeLog());
        Outcome("groupby-result-noelement-aggregate", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Aggregate((s, v) => T("ag", s + v)))); Value("groupby-result-noelement-aggregate-log", TakeLog());
        Outcome("groupby-result-noelement-aggregate-seed", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("groupby-result-noelement-aggregate-seed-log", TakeLog());
        Outcome("groupby-result-noelement-aggregate-result", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("groupby-result-noelement-aggregate-result-log", TakeLog());
        Outcome("groupby-result-noelement-tohashset", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToHashSet())); Value("groupby-result-noelement-tohashset-log", TakeLog());
        Outcome("groupby-result-noelement-todictionary", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToDictionary(v => T("dk", v)))); Value("groupby-result-noelement-todictionary-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-toarray", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToArray())); Value("groupby-result-noelement-toarray-log", TakeLog());
        Outcome("groupby-result-noelement-tolist", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToList())); Value("groupby-result-noelement-tolist-log", TakeLog());
        Outcome("groupby-result-noelement-longcount-pred", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).LongCount(v => T("p", v) > 2))); Value("groupby-result-noelement-longcount-pred-log", TakeLog());
        Outcome("groupby-result-noelement-firstordefault-pred", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).FirstOrDefault(v => T("p", v) > 3))); Value("groupby-result-noelement-firstordefault-pred-log", TakeLog());
        Outcome("groupby-result-noelement-firstordefault-default", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).FirstOrDefault(-1))); Value("groupby-result-noelement-firstordefault-default-log", TakeLog());
        Outcome("groupby-result-noelement-firstordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("groupby-result-noelement-firstordefault-pred-default-log", TakeLog());
        Outcome("groupby-result-noelement-last-pred", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Last(v => T("p", v) > 3))); Value("groupby-result-noelement-last-pred-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).LastOrDefault())); Value("groupby-result-noelement-lastordefault-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-lastordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).LastOrDefault(v => T("p", v) > 100, -1))); Value("groupby-result-noelement-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-single", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Single())); Value("groupby-result-noelement-single-log", TakeLog());
        Outcome("groupby-result-noelement-singleordefault", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SingleOrDefault())); Value("groupby-result-noelement-singleordefault-log", TakeLog());
        Outcome("groupby-result-noelement-singleordefault-pred", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SingleOrDefault(v => T("p", v) == 14))); Value("groupby-result-noelement-singleordefault-pred-log", TakeLog());
        Outcome("groupby-result-noelement-singleordefault-default", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SingleOrDefault(-1))); Value("groupby-result-noelement-singleordefault-default-log", TakeLog());
        Outcome("groupby-result-noelement-singleordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("groupby-result-noelement-singleordefault-pred-default-log", TakeLog());
        Outcome("groupby-result-noelement-elementatordefault", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ElementAtOrDefault(20))); Value("groupby-result-noelement-elementatordefault-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-max-selector", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Max(v => T("sel", v)))); Value("groupby-result-noelement-max-selector-log", TakeLog());
        Outcome("groupby-result-noelement-min", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Min())); Value("groupby-result-noelement-min-log", TakeLog());
        Outcome("groupby-result-noelement-average", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Average())); Value("groupby-result-noelement-average-log", TakeLog());
        Outcome("groupby-result-noelement-minby", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).MinBy(v => T("mk", v % 3)))); Value("groupby-result-noelement-minby-log", TakeLog());
        Outcome("groupby-result-noelement-maxby", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).MaxBy(v => T("mk", v % 3)))); Value("groupby-result-noelement-maxby-log", TakeLog());
        Outcome("groupby-result-noelement-todictionary-element", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("groupby-result-noelement-todictionary-element-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-tohashset-comparer", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToHashSet(tc))); Value("groupby-result-noelement-tohashset-comparer-log", TakeLog());
        Outcome("groupby-result-noelement-tohashset-comparer-default", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToHashSet(EqualityComparer<int>.Default))); Value("groupby-result-noelement-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-contains-comparer", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Contains(14, tc))); Value("groupby-result-noelement-contains-comparer-log", TakeLog());
        Outcome("groupby-result-noelement-contains-comparer-default", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Contains(14, EqualityComparer<int>.Default))); Value("groupby-result-noelement-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-result-noelement-sequenceequal", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SequenceEqual(new[] { 4, 1, 3 }))); Value("groupby-result-noelement-sequenceequal-log", TakeLog()); // fallback
    }
}
