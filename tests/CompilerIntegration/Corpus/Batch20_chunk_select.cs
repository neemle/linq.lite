#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (Distinct, set operators, ordering, head chunk-select): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    static void Batch20_chunk_select()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("chunk-select-count", () => Show(a.Chunk(3).Select(c => c.Length).Count())); Value("chunk-select-count-log", TakeLog()); // fallback
        Outcome("chunk-select-count-pred", () => Show(a.Chunk(3).Select(c => c.Length).Count(v => T("p", v) > 2))); Value("chunk-select-count-pred-log", TakeLog()); // fallback
        Outcome("chunk-select-longcount", () => Show(a.Chunk(3).Select(c => c.Length).LongCount())); Value("chunk-select-longcount-log", TakeLog()); // fallback
        Outcome("chunk-select-any", () => Show(a.Chunk(3).Select(c => c.Length).Any())); Value("chunk-select-any-log", TakeLog()); // fallback
        Outcome("chunk-select-any-pred", () => Show(a.Chunk(3).Select(c => c.Length).Any(v => T("p", v) > 3))); Value("chunk-select-any-pred-log", TakeLog()); // fallback
        Outcome("chunk-select-all", () => Show(a.Chunk(3).Select(c => c.Length).All(v => T("p", v) > 0))); Value("chunk-select-all-log", TakeLog()); // fallback
        Outcome("chunk-select-first", () => Show(a.Chunk(3).Select(c => c.Length).First())); Value("chunk-select-first-log", TakeLog()); // fallback
        Outcome("chunk-select-first-pred", () => Show(a.Chunk(3).Select(c => c.Length).First(v => T("p", v) > 3))); Value("chunk-select-first-pred-log", TakeLog()); // fallback
        Outcome("chunk-select-firstordefault", () => Show(a.Chunk(3).Select(c => c.Length).FirstOrDefault())); Value("chunk-select-firstordefault-log", TakeLog()); // fallback
        Outcome("chunk-select-last", () => Show(a.Chunk(3).Select(c => c.Length).Last())); Value("chunk-select-last-log", TakeLog()); // fallback
        Outcome("chunk-select-single-pred", () => Show(a.Chunk(3).Select(c => c.Length).Single(v => T("p", v) > 0))); Value("chunk-select-single-pred-log", TakeLog()); // fallback
        Outcome("chunk-select-elementat", () => Show(a.Chunk(3).Select(c => c.Length).ElementAt(2))); Value("chunk-select-elementat-log", TakeLog()); // fallback
        Outcome("chunk-select-contains", () => Show(a.Chunk(3).Select(c => c.Length).Contains(14))); Value("chunk-select-contains-log", TakeLog()); // fallback
        Outcome("chunk-select-sum", () => Show(a.Chunk(3).Select(c => c.Length).Sum())); Value("chunk-select-sum-log", TakeLog()); // fallback
        Outcome("chunk-select-sum-selector", () => Show(a.Chunk(3).Select(c => c.Length).Sum(v => T("sel", v)))); Value("chunk-select-sum-selector-log", TakeLog()); // fallback
        Outcome("chunk-select-max", () => Show(a.Chunk(3).Select(c => c.Length).Max())); Value("chunk-select-max-log", TakeLog()); // fallback
        Outcome("chunk-select-min-selector", () => Show(a.Chunk(3).Select(c => c.Length).Min(v => T("sel", v)))); Value("chunk-select-min-selector-log", TakeLog()); // fallback
        Outcome("chunk-select-average-selector", () => Show(a.Chunk(3).Select(c => c.Length).Average(v => T("sel", v)))); Value("chunk-select-average-selector-log", TakeLog()); // fallback
        Outcome("chunk-select-aggregate", () => Show(a.Chunk(3).Select(c => c.Length).Aggregate((s, v) => T("ag", s + v)))); Value("chunk-select-aggregate-log", TakeLog()); // fallback
        Outcome("chunk-select-aggregate-seed", () => Show(a.Chunk(3).Select(c => c.Length).Aggregate(0, (s, v) => T("ag", s + v)))); Value("chunk-select-aggregate-seed-log", TakeLog()); // fallback
        Outcome("chunk-select-aggregate-result", () => Show(a.Chunk(3).Select(c => c.Length).Aggregate(0, (s, v) => T("ag", s + v), s => T("ar", s * 2)))); Value("chunk-select-aggregate-result-log", TakeLog()); // fallback
        Outcome("chunk-select-tohashset", () => Show(a.Chunk(3).Select(c => c.Length).ToHashSet())); Value("chunk-select-tohashset-log", TakeLog()); // fallback
        Outcome("chunk-select-todictionary", () => Show(a.Chunk(3).Select(c => c.Length).ToDictionary(v => T("dk", v)))); Value("chunk-select-todictionary-log", TakeLog()); // fallback
        Outcome("chunk-select-toarray", () => Show(a.Chunk(3).Select(c => c.Length).ToArray())); Value("chunk-select-toarray-log", TakeLog()); // fallback
        Outcome("chunk-select-tolist", () => Show(a.Chunk(3).Select(c => c.Length).ToList())); Value("chunk-select-tolist-log", TakeLog()); // fallback
        Outcome("chunk-select-longcount-pred", () => Show(a.Chunk(3).Select(c => c.Length).LongCount(v => T("p", v) > 2))); Value("chunk-select-longcount-pred-log", TakeLog()); // fallback
        Outcome("chunk-select-firstordefault-pred", () => Show(a.Chunk(3).Select(c => c.Length).FirstOrDefault(v => T("p", v) > 3))); Value("chunk-select-firstordefault-pred-log", TakeLog()); // fallback
        Outcome("chunk-select-firstordefault-default", () => Show(a.Chunk(3).Select(c => c.Length).FirstOrDefault(-1))); Value("chunk-select-firstordefault-default-log", TakeLog()); // fallback
        Outcome("chunk-select-firstordefault-pred-default", () => Show(a.Chunk(3).Select(c => c.Length).FirstOrDefault(v => T("p", v) > 100, -1))); Value("chunk-select-firstordefault-pred-default-log", TakeLog()); // fallback
        Outcome("chunk-select-last-pred", () => Show(a.Chunk(3).Select(c => c.Length).Last(v => T("p", v) > 3))); Value("chunk-select-last-pred-log", TakeLog()); // fallback
        Outcome("chunk-select-lastordefault", () => Show(a.Chunk(3).Select(c => c.Length).LastOrDefault())); Value("chunk-select-lastordefault-log", TakeLog()); // fallback
        Outcome("chunk-select-lastordefault-pred-default", () => Show(a.Chunk(3).Select(c => c.Length).LastOrDefault(v => T("p", v) > 100, -1))); Value("chunk-select-lastordefault-pred-default-log", TakeLog()); // fallback
        Outcome("chunk-select-single", () => Show(a.Chunk(3).Select(c => c.Length).Single())); Value("chunk-select-single-log", TakeLog()); // fallback
        Outcome("chunk-select-singleordefault", () => Show(a.Chunk(3).Select(c => c.Length).SingleOrDefault())); Value("chunk-select-singleordefault-log", TakeLog()); // fallback
        Outcome("chunk-select-singleordefault-pred", () => Show(a.Chunk(3).Select(c => c.Length).SingleOrDefault(v => T("p", v) == 14))); Value("chunk-select-singleordefault-pred-log", TakeLog()); // fallback
        Outcome("chunk-select-singleordefault-default", () => Show(a.Chunk(3).Select(c => c.Length).SingleOrDefault(-1))); Value("chunk-select-singleordefault-default-log", TakeLog()); // fallback
        Outcome("chunk-select-singleordefault-pred-default", () => Show(a.Chunk(3).Select(c => c.Length).SingleOrDefault(v => T("p", v) > 100, -1))); Value("chunk-select-singleordefault-pred-default-log", TakeLog()); // fallback
        Outcome("chunk-select-elementatordefault", () => Show(a.Chunk(3).Select(c => c.Length).ElementAtOrDefault(20))); Value("chunk-select-elementatordefault-log", TakeLog()); // fallback
        Outcome("chunk-select-max-selector", () => Show(a.Chunk(3).Select(c => c.Length).Max(v => T("sel", v)))); Value("chunk-select-max-selector-log", TakeLog()); // fallback
        Outcome("chunk-select-min", () => Show(a.Chunk(3).Select(c => c.Length).Min())); Value("chunk-select-min-log", TakeLog()); // fallback
        Outcome("chunk-select-average", () => Show(a.Chunk(3).Select(c => c.Length).Average())); Value("chunk-select-average-log", TakeLog()); // fallback
        Outcome("chunk-select-minby", () => Show(a.Chunk(3).Select(c => c.Length).MinBy(v => T("mk", v % 3)))); Value("chunk-select-minby-log", TakeLog()); // fallback
        Outcome("chunk-select-maxby", () => Show(a.Chunk(3).Select(c => c.Length).MaxBy(v => T("mk", v % 3)))); Value("chunk-select-maxby-log", TakeLog()); // fallback
        Outcome("chunk-select-todictionary-element", () => Show(a.Chunk(3).Select(c => c.Length).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("chunk-select-todictionary-element-log", TakeLog()); // fallback
        Outcome("chunk-select-tohashset-comparer", () => Show(a.Chunk(3).Select(c => c.Length).ToHashSet(tc))); Value("chunk-select-tohashset-comparer-log", TakeLog()); // fallback
        Outcome("chunk-select-tohashset-comparer-default", () => Show(a.Chunk(3).Select(c => c.Length).ToHashSet(EqualityComparer<int>.Default))); Value("chunk-select-tohashset-comparer-default-log", TakeLog()); // fallback
        Outcome("chunk-select-contains-comparer", () => Show(a.Chunk(3).Select(c => c.Length).Contains(14, tc))); Value("chunk-select-contains-comparer-log", TakeLog()); // fallback
        Outcome("chunk-select-contains-comparer-default", () => Show(a.Chunk(3).Select(c => c.Length).Contains(14, EqualityComparer<int>.Default))); Value("chunk-select-contains-comparer-default-log", TakeLog()); // fallback
        Outcome("chunk-select-sequenceequal", () => Show(a.Chunk(3).Select(c => c.Length).SequenceEqual(new[] { 4, 1, 3 }))); Value("chunk-select-sequenceequal-log", TakeLog()); // fallback
    }
}
