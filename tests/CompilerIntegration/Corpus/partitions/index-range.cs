#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B batch 5: Index and Range leftovers: Take(Range) after other stages and over sequences without a cheap count, ElementAt with an Index built by new Index and Index.FromEnd, empty and null sources.
internal static partial class Program
{
    [CorpusEntry] static void BatchB5()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14, 9 };
        var la = new List<int>(a);
        IEnumerable<int> ea = a;
        int[]? nullArray = null;
        int[] none = new int[0];
        Outcome("b5-take-range-new-empty", () => Show(new int[0].Take(^2..).ToArray()));
        Outcome("b5-take-range-null-source", () => Show(nullArray!.Take(^2..).ToArray()));
        Outcome("b5-take-range-null-source-count", () => Show(nullArray!.Take(1..^1).Count()));
        Outcome("b5-take-range-enumerable-end", () => Show(ea.Take(^2..).ToArray())); Value("b5-take-range-enumerable-end-log", TakeLog());
        Outcome("b5-take-range-enumerable-start", () => Show(ea.Take(1..3).ToList()));
        Outcome("b5-take-range-enumerable-mid", () => Show(ea.Take(1..^2).ToArray()));
        Outcome("b5-take-range-where-end-count", () => Show(a.Where(x => T("w", x) > 1).Take(^2..).Count())); Value("b5-take-range-where-end-count-log", TakeLog());
        Outcome("b5-take-range-where-end-first", () => Show(a.Where(x => T("w", x) > 1).Take(^3..).First())); Value("b5-take-range-where-end-first-log", TakeLog());
        Outcome("b5-take-range-where-end-last", () => Show(a.Where(x => T("w", x) > 1).Take(^3..).Last())); Value("b5-take-range-where-end-last-log", TakeLog());
        Outcome("b5-take-range-where-mid-toarray", () => Show(a.Where(x => T("w", x) > 1).Take(1..^1).ToArray())); Value("b5-take-range-where-mid-toarray-log", TakeLog());
        Outcome("b5-take-range-select-end", () => Show(a.Select(x => T("s", x) * 2).Take(^3..).ToArray())); Value("b5-take-range-select-end-log", TakeLog());
        Outcome("b5-take-range-select-mid-list", () => Show(la.Select(x => T("s", x) * 2).Take(2..^1).ToList())); Value("b5-take-range-select-mid-list-log", TakeLog());
        Outcome("b5-take-range-select-count", () => Show(a.Select(x => T("s", x)).Take(^3..).Count())); Value("b5-take-range-select-count-log", TakeLog());
        Outcome("b5-take-range-list-count", () => Show(la.Take(^3..).Count()));
        Outcome("b5-take-range-list-first", () => Show(la.Take(2..5).First()));
        Outcome("b5-take-range-list-last", () => Show(la.Take(2..^1).Last()));
        Outcome("b5-take-range-array-elementat", () => Show(a.Take(2..6).ElementAt(1)));
        Outcome("b5-take-range-array-any", () => Show(a.Take(^2..).Any()));
        Outcome("b5-elementat-new-index-array", () => Show(a.ElementAt(new Index(2))));
        Outcome("b5-elementat-new-index-end-array", () => Show(a.ElementAt(new Index(2, true))));
        Outcome("b5-elementat-new-index-list", () => Show(la.ElementAtOrDefault(new Index(40))));
        Outcome("b5-elementat-fromend-where", () => Show(a.Where(x => T("w", x) > 1).ElementAt(Index.FromEnd(2)))); Value("b5-elementat-fromend-where-log", TakeLog());
        Outcome("b5-elementat-new-index-where", () => Show(la.Where(x => T("w", x) > 1).ElementAtOrDefault(new Index(40)))); Value("b5-elementat-new-index-where-log", TakeLog());
        Outcome("b5-elementat-fromend-enumerable", () => Show(ea.ElementAt(^3)));
        Outcome("b5-elementat-fromend-select", () => Show(a.Select(x => T("s", x)).ElementAt(^3))); Value("b5-elementat-fromend-select-log", TakeLog());
        Outcome("b5-elementat-fromend-select-default", () => Show(la.Select(x => T("s", x)).ElementAtOrDefault(^20))); Value("b5-elementat-fromend-select-default-log", TakeLog());
        Outcome("b5-elementat-start-select", () => Show(a.Select(x => T("s", x)).ElementAt(new Index(3)))); Value("b5-elementat-start-select-log", TakeLog());
        Outcome("b5-elementat-fromend-skip", () => Show(a.Skip(2).ElementAt(^2)));
        Outcome("b5-elementat-fromend-take", () => Show(la.Take(5).ElementAtOrDefault(^2)));
        // TakeLast before a terminal that reads the sequence: the BCL's TakeLast iterator is no list and has no cheap count, so the source is read whole and the terminal enumerates the queue.
        Outcome("b5-takelast-where-count", () => Show(a.Where(x => T("w", x) > 1).TakeLast(3).Count())); Value("b5-takelast-where-count-log", TakeLog());
        Outcome("b5-takelast-where-count-pred", () => Show(a.Where(x => T("w", x) > 1).TakeLast(4).Count(v => T("p", v) % 2 == 0))); Value("b5-takelast-where-count-pred-log", TakeLog());
        Outcome("b5-takelast-where-any", () => Show(a.Where(x => T("w", x) > 100).TakeLast(3).Any())); Value("b5-takelast-where-any-log", TakeLog());
        Outcome("b5-takelast-where-any-pred", () => Show(la.Where(x => T("w", x) > 1).TakeLast(3).Any(v => T("p", v) > 10))); Value("b5-takelast-where-any-pred-log", TakeLog());
        Outcome("b5-takelast-where-first", () => Show(a.Where(x => T("w", x) > 1).TakeLast(3).First())); Value("b5-takelast-where-first-log", TakeLog());
        Outcome("b5-takelast-where-first-empty", () => Show(a.Where(x => x > 100).TakeLast(3).First()));
        Outcome("b5-takelast-where-firstordefault-default", () => Show(a.Where(x => x > 100).TakeLast(3).FirstOrDefault(-7)));
        Outcome("b5-takelast-where-first-pred", () => Show(a.Where(x => T("w", x) > 1).TakeLast(5).First(v => T("p", v) > 3))); Value("b5-takelast-where-first-pred-log", TakeLog());
        Outcome("b5-takelast-where-first-pred-none", () => Show(a.Where(x => x > 1).TakeLast(5).First(v => v > 100)));
        Outcome("b5-takelast-where-last", () => Show(a.Where(x => T("w", x) > 1).TakeLast(3).Last())); Value("b5-takelast-where-last-log", TakeLog());
        Outcome("b5-takelast-where-last-pred", () => Show(a.Where(x => T("w", x) > 1).TakeLast(5).Last(v => T("p", v) < 10))); Value("b5-takelast-where-last-pred-log", TakeLog());
        Outcome("b5-takelast-where-lastordefault-default", () => Show(a.Where(x => x > 1).TakeLast(5).LastOrDefault(v => v > 100, -3)));
        Outcome("b5-takelast-where-elementat", () => Show(a.Where(x => T("w", x) > 1).TakeLast(4).ElementAt(2))); Value("b5-takelast-where-elementat-log", TakeLog());
        Outcome("b5-takelast-where-elementat-out", () => Show(a.Where(x => x > 1).TakeLast(4).ElementAt(9)));
        Outcome("b5-takelast-where-elementatordefault-out", () => Show(a.Where(x => x > 1).TakeLast(4).ElementAtOrDefault(-1)));
        Outcome("b5-takelast-where-zero-first", () => Show(a.Where(x => T("w", x) > 1).TakeLast(0).FirstOrDefault(-1))); Value("b5-takelast-where-zero-first-log", TakeLog());
        Outcome("b5-takelast-where-zero-count", () => Show(a.Where(x => T("w", x) > 1).TakeLast(0).Count())); Value("b5-takelast-where-zero-count-log", TakeLog());
        Outcome("b5-takelast-null-source", () => Show(nullArray!.Where(x => x > 1).TakeLast(2).Count()));
        Outcome("b5-take-range-where-end-count-more", () => Show(a.Where(x => x > 1).Take(^30..).Count()));
        Outcome("b5-elementat-index-start-prop", () => Show(a.ElementAt(Index.Start)));
        Outcome("b5-elementat-index-end-prop", () => Show(la.ElementAtOrDefault(Index.End)));
        Outcome("b5-elementat-index-fromstart", () => Show(a.ElementAt(Index.FromStart(3))));
        Outcome("b5-elementat-index-fromend", () => Show(a.ElementAt(Index.FromEnd(3))));
        Outcome("b5-elementat-index-fromend-list-out", () => Show(la.ElementAtOrDefault(Index.FromEnd(30))));
        Outcome("b5-elementat-index-new-where-end", () => Show(a.Where(x => T("w", x) > 1).ElementAt(new Index(2, true)))); Value("b5-elementat-index-new-where-end-log", TakeLog());
        Outcome("b5-elementat-index-new-where-start", () => Show(a.Where(x => T("w", x) > 1).ElementAt(new Index(2)))); Value("b5-elementat-index-new-where-start-log", TakeLog());
        Outcome("b5-elementat-index-null-source-where", () => Show(nullArray!.Where(x => x > 1).ElementAtOrDefault(new Index(1, true))));
        Outcome("b5-elementat-index-null-source", () => Show(nullArray!.ElementAt(Index.FromEnd(1))));
        Outcome("b5-select-elementat-index-end-null", () => Show(nullArray!.Select(x => x * 2).ElementAt(^1)));
        Outcome("b5-select-elementat-index-two-selects", () => Show(la.Select(x => T("s1", x) + 1).Select(x => T("s2", x) * 2).ElementAt(^2))); Value("b5-select-elementat-index-two-selects-log", TakeLog());
        Outcome("b5-select-elementat-index-out", () => Show(a.Select(x => T("s", x)).ElementAt(^30)));
        Outcome("b5-select-elementat-index-start-out", () => Show(la.Select(x => T("s", x)).ElementAtOrDefault(new Index(30))));
    }
}
