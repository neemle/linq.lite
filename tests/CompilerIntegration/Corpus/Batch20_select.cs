#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Sources and simple stages, head select): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_select()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("select-count", () => Show(a.Select(x => T("s", x)).Count())); Value("select-count-log", TakeLog()); // fallback
        Outcome("select-count-pred", () => Show(a.Select(x => T("s", x)).Count(v => T("p", v) > 2))); Value("select-count-pred-log", TakeLog());
        Outcome("select-longcount", () => Show(a.Select(x => T("s", x)).LongCount())); Value("select-longcount-log", TakeLog()); // fallback
        Outcome("select-any", () => Show(a.Select(x => T("s", x)).Any())); Value("select-any-log", TakeLog()); // fallback
        Outcome("select-any-pred", () => Show(a.Select(x => T("s", x)).Any(v => T("p", v) > 3))); Value("select-any-pred-log", TakeLog());
        Outcome("select-all", () => Show(a.Select(x => T("s", x)).All(v => T("p", v) > 0))); Value("select-all-log", TakeLog());
        Outcome("select-first", () => Show(a.Select(x => T("s", x)).First())); Value("select-first-log", TakeLog());
        Outcome("select-first-pred", () => Show(a.Select(x => T("s", x)).First(v => T("p", v) > 3))); Value("select-first-pred-log", TakeLog());
        Outcome("select-firstordefault", () => Show(a.Select(x => T("s", x)).FirstOrDefault())); Value("select-firstordefault-log", TakeLog());
        Outcome("select-last", () => Show(a.Select(x => T("s", x)).Last())); Value("select-last-log", TakeLog()); // fallback
        Outcome("select-single-pred", () => Show(a.Select(x => T("s", x)).Single(v => T("p", v) > 0))); Value("select-single-pred-log", TakeLog());
        Outcome("select-elementat", () => Show(a.Select(x => T("s", x)).ElementAt(2))); Value("select-elementat-log", TakeLog()); // fallback
        Outcome("select-contains", () => Show(a.Select(x => T("s", x)).Contains(14))); Value("select-contains-log", TakeLog());
        Outcome("select-sum", () => Show(a.Select(x => T("s", x)).Sum())); Value("select-sum-log", TakeLog());
        Outcome("select-sum-selector", () => Show(a.Select(x => T("s", x)).Sum(v => T("sel", v)))); Value("select-sum-selector-log", TakeLog());
        Outcome("select-max", () => Show(a.Select(x => T("s", x)).Max())); Value("select-max-log", TakeLog());
        Outcome("select-min-selector", () => Show(a.Select(x => T("s", x)).Min(v => T("sel", v)))); Value("select-min-selector-log", TakeLog());
        Outcome("select-average-selector", () => Show(a.Select(x => T("s", x)).Average(v => T("sel", v)))); Value("select-average-selector-log", TakeLog());
        Outcome("select-aggregate", () => Show(a.Select(x => T("s", x)).Aggregate((s, v) => T("ag", s + v)))); Value("select-aggregate-log", TakeLog());
        Outcome("select-aggregate-seed", () => Show(a.Select(x => T("s", x)).Aggregate(0, (s, v) => T("ag", s + v)))); Value("select-aggregate-seed-log", TakeLog());
        Outcome("select-aggregate-result", () => Show(a.Select(x => T("s", x)).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("select-aggregate-result-log", TakeLog());
        Outcome("select-tohashset", () => Show(a.Select(x => T("s", x)).ToHashSet())); Value("select-tohashset-log", TakeLog());
        Outcome("select-todictionary", () => Show(a.Select(x => T("s", x)).ToDictionary(v => T("dk", v)))); Value("select-todictionary-log", TakeLog());
        Outcome("select-toarray", () => Show(a.Select(x => T("s", x)).ToArray())); Value("select-toarray-log", TakeLog());
        Outcome("select-tolist", () => Show(a.Select(x => T("s", x)).ToList())); Value("select-tolist-log", TakeLog());
        Outcome("select-longcount-pred", () => Show(a.Select(x => T("s", x)).LongCount(v => T("p", v) > 2))); Value("select-longcount-pred-log", TakeLog());
        Outcome("select-firstordefault-pred", () => Show(a.Select(x => T("s", x)).FirstOrDefault(v => T("p", v) > 3))); Value("select-firstordefault-pred-log", TakeLog());
        Outcome("select-firstordefault-default", () => Show(a.Select(x => T("s", x)).FirstOrDefault(-1))); Value("select-firstordefault-default-log", TakeLog());
        Outcome("select-firstordefault-pred-default", () => Show(a.Select(x => T("s", x)).FirstOrDefault(v => T("p", v) > 100, -1))); Value("select-firstordefault-pred-default-log", TakeLog());
        Outcome("select-last-pred", () => Show(a.Select(x => T("s", x)).Last(v => T("p", v) > 3))); Value("select-last-pred-log", TakeLog()); // fallback
        Outcome("select-lastordefault", () => Show(a.Select(x => T("s", x)).LastOrDefault())); Value("select-lastordefault-log", TakeLog()); // fallback
        Outcome("select-lastordefault-pred-default", () => Show(a.Select(x => T("s", x)).LastOrDefault(v => T("p", v) > 100, -1))); Value("select-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("select-single", () => Show(a.Select(x => T("s", x)).Single())); Value("select-single-log", TakeLog());
        Outcome("select-singleordefault", () => Show(a.Select(x => T("s", x)).SingleOrDefault())); Value("select-singleordefault-log", TakeLog());
        Outcome("select-singleordefault-pred", () => Show(a.Select(x => T("s", x)).SingleOrDefault(v => T("p", v) == 14))); Value("select-singleordefault-pred-log", TakeLog());
        Outcome("select-singleordefault-default", () => Show(a.Select(x => T("s", x)).SingleOrDefault(-1))); Value("select-singleordefault-default-log", TakeLog());
        Outcome("select-singleordefault-pred-default", () => Show(a.Select(x => T("s", x)).SingleOrDefault(v => T("p", v) > 100, -1))); Value("select-singleordefault-pred-default-log", TakeLog());
        Outcome("select-elementatordefault", () => Show(a.Select(x => T("s", x)).ElementAtOrDefault(20))); Value("select-elementatordefault-log", TakeLog()); // fallback
        Outcome("select-max-selector", () => Show(a.Select(x => T("s", x)).Max(v => T("sel", v)))); Value("select-max-selector-log", TakeLog());
        Outcome("select-min", () => Show(a.Select(x => T("s", x)).Min())); Value("select-min-log", TakeLog());
        Outcome("select-average", () => Show(a.Select(x => T("s", x)).Average())); Value("select-average-log", TakeLog());
        Outcome("select-minby", () => Show(a.Select(x => T("s", x)).MinBy(v => T("mk", v % 3)))); Value("select-minby-log", TakeLog());
        Outcome("select-maxby", () => Show(a.Select(x => T("s", x)).MaxBy(v => T("mk", v % 3)))); Value("select-maxby-log", TakeLog());
        Outcome("select-todictionary-element", () => Show(a.Select(x => T("s", x)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("select-todictionary-element-log", TakeLog());
        Outcome("select-tohashset-comparer", () => Show(a.Select(x => T("s", x)).ToHashSet(tc))); Value("select-tohashset-comparer-log", TakeLog());
        Outcome("select-tohashset-comparer-default", () => Show(a.Select(x => T("s", x)).ToHashSet(EqualityComparer<int>.Default))); Value("select-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("select-contains-comparer", () => Show(a.Select(x => T("s", x)).Contains(14, tc))); Value("select-contains-comparer-log", TakeLog());
        Outcome("select-contains-comparer-default", () => Show(a.Select(x => T("s", x)).Contains(14, EqualityComparer<int>.Default))); Value("select-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("select-sequenceequal", () => Show(a.Select(x => T("s", x)).SequenceEqual(new[] { 4, 1, 3 }))); Value("select-sequenceequal-log", TakeLog()); // fallback
    }
}
