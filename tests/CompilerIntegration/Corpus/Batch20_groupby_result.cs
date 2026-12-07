#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (GroupBy, head groupby-result): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_groupby_result()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("groupby-result-count", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Count())); Value("groupby-result-count-log", TakeLog()); // fallback
        Outcome("groupby-result-count-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Count(v => T("p", v) > 2))); Value("groupby-result-count-pred-log", TakeLog());
        Outcome("groupby-result-longcount", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).LongCount())); Value("groupby-result-longcount-log", TakeLog()); // fallback
        Outcome("groupby-result-any", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Any())); Value("groupby-result-any-log", TakeLog()); // fallback
        Outcome("groupby-result-any-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Any(v => T("p", v) > 3))); Value("groupby-result-any-pred-log", TakeLog());
        Outcome("groupby-result-all", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).All(v => T("p", v) > 0))); Value("groupby-result-all-log", TakeLog());
        Outcome("groupby-result-first", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).First())); Value("groupby-result-first-log", TakeLog());
        Outcome("groupby-result-first-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).First(v => T("p", v) > 3))); Value("groupby-result-first-pred-log", TakeLog());
        Outcome("groupby-result-firstordefault", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).FirstOrDefault())); Value("groupby-result-firstordefault-log", TakeLog());
        Outcome("groupby-result-last", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Last())); Value("groupby-result-last-log", TakeLog()); // fallback
        Outcome("groupby-result-single-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Single(v => T("p", v) > 0))); Value("groupby-result-single-pred-log", TakeLog());
        Outcome("groupby-result-elementat", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ElementAt(2))); Value("groupby-result-elementat-log", TakeLog()); // fallback
        Outcome("groupby-result-contains", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Contains(14))); Value("groupby-result-contains-log", TakeLog());
        Outcome("groupby-result-sum", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Sum())); Value("groupby-result-sum-log", TakeLog());
        Outcome("groupby-result-sum-selector", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Sum(v => T("sel", v)))); Value("groupby-result-sum-selector-log", TakeLog());
        Outcome("groupby-result-max", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Max())); Value("groupby-result-max-log", TakeLog());
        Outcome("groupby-result-min-selector", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Min(v => T("sel", v)))); Value("groupby-result-min-selector-log", TakeLog());
        Outcome("groupby-result-average-selector", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Average(v => T("sel", v)))); Value("groupby-result-average-selector-log", TakeLog());
        Outcome("groupby-result-aggregate", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Aggregate((s, v) => T("ag", s + v)))); Value("groupby-result-aggregate-log", TakeLog());
        Outcome("groupby-result-aggregate-seed", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("groupby-result-aggregate-seed-log", TakeLog());
        Outcome("groupby-result-aggregate-result", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("groupby-result-aggregate-result-log", TakeLog());
        Outcome("groupby-result-tohashset", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToHashSet())); Value("groupby-result-tohashset-log", TakeLog());
        Outcome("groupby-result-todictionary", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToDictionary(v => T("dk", v)))); Value("groupby-result-todictionary-log", TakeLog()); // fallback
        Outcome("groupby-result-toarray", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToArray())); Value("groupby-result-toarray-log", TakeLog());
        Outcome("groupby-result-tolist", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToList())); Value("groupby-result-tolist-log", TakeLog());
        Outcome("groupby-result-longcount-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).LongCount(v => T("p", v) > 2))); Value("groupby-result-longcount-pred-log", TakeLog());
        Outcome("groupby-result-firstordefault-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).FirstOrDefault(v => T("p", v) > 3))); Value("groupby-result-firstordefault-pred-log", TakeLog());
        Outcome("groupby-result-firstordefault-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).FirstOrDefault(-1))); Value("groupby-result-firstordefault-default-log", TakeLog());
        Outcome("groupby-result-firstordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("groupby-result-firstordefault-pred-default-log", TakeLog());
        Outcome("groupby-result-last-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Last(v => T("p", v) > 3))); Value("groupby-result-last-pred-log", TakeLog()); // fallback
        Outcome("groupby-result-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).LastOrDefault())); Value("groupby-result-lastordefault-log", TakeLog()); // fallback
        Outcome("groupby-result-lastordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).LastOrDefault(v => T("p", v) > 100, -1))); Value("groupby-result-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("groupby-result-single", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Single())); Value("groupby-result-single-log", TakeLog());
        Outcome("groupby-result-singleordefault", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SingleOrDefault())); Value("groupby-result-singleordefault-log", TakeLog());
        Outcome("groupby-result-singleordefault-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SingleOrDefault(v => T("p", v) == 14))); Value("groupby-result-singleordefault-pred-log", TakeLog());
        Outcome("groupby-result-singleordefault-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SingleOrDefault(-1))); Value("groupby-result-singleordefault-default-log", TakeLog());
        Outcome("groupby-result-singleordefault-pred-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("groupby-result-singleordefault-pred-default-log", TakeLog());
        Outcome("groupby-result-elementatordefault", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ElementAtOrDefault(20))); Value("groupby-result-elementatordefault-log", TakeLog()); // fallback
        Outcome("groupby-result-max-selector", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Max(v => T("sel", v)))); Value("groupby-result-max-selector-log", TakeLog());
        Outcome("groupby-result-min", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Min())); Value("groupby-result-min-log", TakeLog());
        Outcome("groupby-result-average", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Average())); Value("groupby-result-average-log", TakeLog());
        Outcome("groupby-result-minby", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).MinBy(v => T("mk", v % 3)))); Value("groupby-result-minby-log", TakeLog());
        Outcome("groupby-result-maxby", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).MaxBy(v => T("mk", v % 3)))); Value("groupby-result-maxby-log", TakeLog());
        Outcome("groupby-result-todictionary-element", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("groupby-result-todictionary-element-log", TakeLog()); // fallback
        Outcome("groupby-result-tohashset-comparer", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToHashSet(tc))); Value("groupby-result-tohashset-comparer-log", TakeLog());
        Outcome("groupby-result-tohashset-comparer-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).ToHashSet(EqualityComparer<int>.Default))); Value("groupby-result-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-result-contains-comparer", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Contains(14, tc))); Value("groupby-result-contains-comparer-log", TakeLog());
        Outcome("groupby-result-contains-comparer-default", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).Contains(14, EqualityComparer<int>.Default))); Value("groupby-result-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("groupby-result-sequenceequal", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + string.Join("+", g).Length)).SequenceEqual(new[] { 4, 1, 3 }))); Value("groupby-result-sequenceequal-log", TakeLog()); // fallback
    }
}
