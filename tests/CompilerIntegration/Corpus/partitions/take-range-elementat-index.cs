#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B batch 7: Take(Range) after Select over an array or a List<T>, ElementAt(Index) over Skip and Take, ToDictionary after Select with Skip and Take.
internal static partial class Program
{
    [CorpusEntry] static void BatchB7()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14, 9 };
        var la = new List<int>(a);
        int[] none = new int[0];
        int[]? nullArray = null;
        Outcome("b7-select-range-start-toarray", () => Show(a.Select(x => T("s", x) * 2).Take(1..4).ToArray())); Value("b7-select-range-start-toarray-log", TakeLog());
        Outcome("b7-select-range-open-end-tolist", () => Show(la.Select(x => T("s", x) * 2).Take(3..).ToList())); Value("b7-select-range-open-end-tolist-log", TakeLog());
        Outcome("b7-select-range-open-start-first", () => Show(a.Select(x => T("s", x) * 2).Take(..3).First())); Value("b7-select-range-open-start-first-log", TakeLog());
        Outcome("b7-select-range-start-last", () => Show(la.Select(x => T("s", x)).Take(2..6).Last())); Value("b7-select-range-start-last-log", TakeLog());
        Outcome("b7-select-range-start-count", () => Show(a.Select(x => T("s", x)).Take(2..6).Count())); Value("b7-select-range-start-count-log", TakeLog());
        Outcome("b7-select-range-start-elementat", () => Show(a.Select(x => T("s", x)).Take(2..6).ElementAt(1))); Value("b7-select-range-start-elementat-log", TakeLog());
        Outcome("b7-select-range-empty", () => Show(a.Select(x => T("s", x)).Take(4..4).ToArray())); Value("b7-select-range-empty-log", TakeLog());
        Outcome("b7-select-range-reversed", () => Show(a.Select(x => T("s", x)).Take(5..2).ToList())); Value("b7-select-range-reversed-log", TakeLog());
        Outcome("b7-select-range-past-end", () => Show(a.Select(x => T("s", x)).Take(6..40).ToArray())); Value("b7-select-range-past-end-log", TakeLog());
        Outcome("b7-select-range-end-toarray", () => Show(a.Select(x => T("s", x) * 2).Take(^3..).ToArray())); Value("b7-select-range-end-toarray-log", TakeLog());
        Outcome("b7-select-range-end-mid-tolist", () => Show(la.Select(x => T("s", x) * 2).Take(1..^2).ToList())); Value("b7-select-range-end-mid-tolist-log", TakeLog());
        Outcome("b7-select-range-end-first", () => Show(a.Select(x => T("s", x)).Take(^3..).First())); Value("b7-select-range-end-first-log", TakeLog());
        Outcome("b7-select-range-end-firstordefault-empty", () => Show(a.Select(x => T("s", x)).Take(^3..^3).FirstOrDefault(-1))); Value("b7-select-range-end-firstordefault-empty-log", TakeLog());
        Outcome("b7-select-range-end-toarray-big", () => Show(a.Select(x => T("s", x)).Take(^30..).ToArray())); Value("b7-select-range-end-toarray-big-log", TakeLog());
        Outcome("b7-select-range-two-selects", () => Show(la.Select(x => T("s1", x) + 1).Select(x => T("s2", x) * 2).Take(2..5).ToArray())); Value("b7-select-range-two-selects-log", TakeLog());
        Outcome("b7-select-range-null-source", () => Show(nullArray!.Select(x => x).Take(1..3).ToArray()));
        Outcome("b7-select-range-empty-source", () => Show(none.Select(x => x).Take(^2..).ToArray()));
        int sk = 2, tk = 5;
        Outcome("b7-skip-elementat-end", () => Show(a.Skip(2).ElementAt(^2)));
        Outcome("b7-take-elementat-end-list", () => Show(la.Take(5).ElementAtOrDefault(^2)));
        Outcome("b7-skip-take-elementat-end", () => Show(a.Skip(sk).Take(tk).ElementAt(^1)));
        Outcome("b7-take-skip-elementat-end", () => Show(la.Take(tk).Skip(sk).ElementAt(^1)));
        Outcome("b7-skip-elementat-start-index", () => Show(a.Skip(2).ElementAt(new Index(1))));
        Outcome("b7-skip-elementat-end-out", () => Show(a.Skip(2).ElementAtOrDefault(^30)));
        Outcome("b7-skip-all-elementat-end", () => Show(a.Skip(30).ElementAtOrDefault(^1)));
        Outcome("b7-take-zero-elementat-end", () => Show(la.Take(0).ElementAtOrDefault(^1)));
        Outcome("b7-skip-negative-elementat-end", () => Show(a.Skip(-3).ElementAt(^1)));
        Outcome("b7-select-skip-elementat-end", () => Show(a.Select(x => T("s", x)).Skip(2).ElementAt(^2))); Value("b7-select-skip-elementat-end-log", TakeLog());
        Outcome("b7-select-take-elementat-end-list", () => Show(la.Select(x => T("s", x)).Take(5).ElementAt(^1))); Value("b7-select-take-elementat-end-list-log", TakeLog());
        Outcome("b7-skip-null-source-elementat-end", () => Show(nullArray!.Skip(1).ElementAt(^1)));
        Outcome("b7-todict-select-skip", () => Show(a.Select(x => T("s", x)).Skip(2).ToDictionary(x => x % 100 + T("k", x), x => x * 2))); Value("b7-todict-select-skip-log", TakeLog());
        Outcome("b7-todict-select-skip-cap", () => Show(la.Select(x => x * 2).Skip(1).Take(4).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b7-todict-select-take-cap", () => Show(a.Select(x => x * 2).Take(3).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b7-todict-select-skip-empty", () => Show(la.Select(x => T("s", x)).Skip(30).ToDictionary(x => x).EnsureCapacity(0))); Value("b7-todict-select-skip-empty-log", TakeLog());
        Outcome("b7-todict-select-takelast", () => Show(a.Select(x => x * 2).TakeLast(3).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b7-todict-range-select", () => Show(a.Select(x => x + 1).Take(2..5).ToDictionary(x => x).EnsureCapacity(0)));
        var tl = new TracedList<int>("tl", 4, 1, 3, 8, 2);
        Outcome("b7-ilistclass-skip-sum", () => Show(tl.Skip(1).Sum())); Value("b7-ilistclass-skip-sum-log", FamilyLog.Take());
        Outcome("b7-ilistclass-take-max", () => Show(tl.Take(3).Max())); Value("b7-ilistclass-take-max-log", FamilyLog.Take());
        Outcome("b7-ilistclass-skip-take-average", () => Show(tl.Skip(1).Take(3).Average())); Value("b7-ilistclass-skip-take-average-log", FamilyLog.Take());
        Outcome("b7-ilistclass-skip-count", () => Show(tl.Skip(2).Count())); Value("b7-ilistclass-skip-count-log", FamilyLog.Take());
        Outcome("b7-ilistclass-skip-elementat", () => Show(tl.Skip(2).ElementAt(1))); Value("b7-ilistclass-skip-elementat-log", FamilyLog.Take());
        Outcome("b7-ilistclass-take-last", () => Show(tl.Take(4).Last())); Value("b7-ilistclass-take-last-log", FamilyLog.Take());
        Outcome("b7-ilistclass-skip-tolist", () => Show(tl.Skip(1).ToList())); Value("b7-ilistclass-skip-tolist-log", FamilyLog.Take());
        Outcome("b7-ilistclass-select-skip-toarray", () => Show(tl.Select(x => x * 2).Skip(2).ToArray())); Value("b7-ilistclass-select-skip-toarray-log", FamilyLog.Take());
        Outcome("b7-ilistclass-skip-single", () => Show(tl.Skip(4).Single())); Value("b7-ilistclass-skip-single-log", FamilyLog.Take());
    }
}
