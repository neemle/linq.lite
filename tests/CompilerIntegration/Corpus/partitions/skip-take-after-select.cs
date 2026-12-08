#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B batch 4: Skip and Take after Select over an array or a List<T>: the BCL's Select iterators turn them into the IList skip-take partition with the selector composed onto it, so a skipped element is never selected.
internal static partial class Program
{
    [CorpusEntry] static void BatchB4()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14, 9 };
        var la = new List<int>(a);
        int[] none = new int[0];
        Outcome("b4-select-skip-toarray", () => Show(a.Select(x => T("s", x) * 2).Skip(3).ToArray())); Value("b4-select-skip-toarray-log", TakeLog());
        Outcome("b4-select-take-tolist", () => Show(la.Select(x => T("s", x) * 2).Take(3).ToList())); Value("b4-select-take-tolist-log", TakeLog());
        Outcome("b4-select-skip-take-toarray", () => Show(a.Select(x => T("s", x) + 1).Skip(2).Take(3).ToArray())); Value("b4-select-skip-take-toarray-log", TakeLog());
        Outcome("b4-select-take-skip-toarray", () => Show(la.Select(x => T("s", x) + 1).Take(5).Skip(2).ToArray())); Value("b4-select-take-skip-toarray-log", TakeLog());
        Outcome("b4-select-skip-count", () => Show(a.Select(x => T("s", x)).Skip(2).Count())); Value("b4-select-skip-count-log", TakeLog());
        Outcome("b4-select-skip-any", () => Show(la.Select(x => T("s", x)).Skip(20).Any())); Value("b4-select-skip-any-log", TakeLog());
        Outcome("b4-select-skip-first", () => Show(a.Select(x => T("s", x) * 3).Skip(4).First())); Value("b4-select-skip-first-log", TakeLog());
        Outcome("b4-select-skip-last", () => Show(a.Select(x => T("s", x) * 3).Skip(4).Last())); Value("b4-select-skip-last-log", TakeLog());
        Outcome("b4-select-take-last", () => Show(la.Select(x => T("s", x) * 3).Take(3).LastOrDefault())); Value("b4-select-take-last-log", TakeLog());
        Outcome("b4-select-skip-elementat", () => Show(a.Select(x => T("s", x) * 3).Skip(2).ElementAt(1))); Value("b4-select-skip-elementat-log", TakeLog());
        Outcome("b4-select-skip-elementatordefault", () => Show(la.Select(x => T("s", x) * 3).Skip(2).ElementAtOrDefault(50))); Value("b4-select-skip-elementatordefault-log", TakeLog());
        Outcome("b4-select-skip-single", () => Show(a.Select(x => T("s", x)).Skip(7).Single())); Value("b4-select-skip-single-log", TakeLog());
        Outcome("b4-select-select-skip-toarray", () => Show(a.Select(x => T("s1", x)).Select(x => T("s2", x) + 1).Skip(5).ToArray())); Value("b4-select-select-skip-toarray-log", TakeLog());
        Outcome("b4-select-skip-select-take", () => Show(a.Select(x => T("s1", x)).Skip(1).Select(x => T("s2", x) * 2).Take(2).ToArray())); Value("b4-select-skip-select-take-log", TakeLog());
        Outcome("b4-select-skip-zero", () => Show(a.Select(x => T("s", x)).Skip(0).ToArray())); Value("b4-select-skip-zero-log", TakeLog());
        Outcome("b4-select-skip-negative", () => Show(a.Select(x => T("s", x)).Skip(-3).ToArray())); Value("b4-select-skip-negative-log", TakeLog());
        Outcome("b4-select-take-zero", () => Show(a.Select(x => T("s", x)).Take(0).ToArray())); Value("b4-select-take-zero-log", TakeLog());
        Outcome("b4-select-skip-beyond", () => Show(a.Select(x => T("s", x)).Skip(50).ToList())); Value("b4-select-skip-beyond-log", TakeLog());
        Outcome("b4-select-empty-skip", () => Show(none.Select(x => T("s", x)).Skip(1).ToArray()));
        Outcome("b4-select-skip-null-source", () => Show(((int[])null!).Select(x => x).Skip(1).ToArray()));
        Outcome("b4-select-skip-null-selector", () => Show(a.Select((Func<int, int>)null!).Skip(1).ToArray()));
        Outcome("b4-select-index-skip", () => Show(a.Select((x, i) => x + i).Skip(2).ToArray()));
        Outcome("b4-select-skip-sum", () => Show(a.Select(x => T("s", x)).Skip(2).Sum())); Value("b4-select-skip-sum-log", TakeLog());
        Outcome("b4-select-skip-where", () => Show(a.Select(x => T("s", x)).Skip(2).Where(x => x > 1).ToArray())); Value("b4-select-skip-where-log", TakeLog());
        Outcome("b4-select-skip-todictionary", () => Show(a.Select(x => T("s", x)).Skip(5).ToDictionary(x => x).Count)); Value("b4-select-skip-todictionary-log", TakeLog());
        // TakeLast as the first window step: the window starts at count - n (the count is cheap and calls no selector).
        Outcome("b4-select-takelast-toarray", () => Show(a.Select(x => T("s", x) * 2).TakeLast(3).ToArray())); Value("b4-select-takelast-toarray-log", TakeLog());
        Outcome("b4-select-takelast-tolist", () => Show(la.Select(x => T("s", x) * 2).TakeLast(3).ToList())); Value("b4-select-takelast-tolist-log", TakeLog());
        Outcome("b4-select-takelast-count", () => Show(a.Select(x => T("s", x)).TakeLast(4).Count())); Value("b4-select-takelast-count-log", TakeLog());
        Outcome("b4-select-takelast-first", () => Show(a.Select(x => T("s", x)).TakeLast(4).First())); Value("b4-select-takelast-first-log", TakeLog());
        Outcome("b4-select-takelast-last", () => Show(la.Select(x => T("s", x)).TakeLast(4).Last())); Value("b4-select-takelast-last-log", TakeLog());
        Outcome("b4-select-takelast-more", () => Show(a.Select(x => T("s", x)).TakeLast(50).ToArray())); Value("b4-select-takelast-more-log", TakeLog());
        Outcome("b4-select-takelast-zero", () => Show(a.Select(x => T("s", x)).TakeLast(0).ToArray())); Value("b4-select-takelast-zero-log", TakeLog());
        Outcome("b4-select-takelast-negative", () => Show(a.Select(x => T("s", x)).TakeLast(-2).ToList())); Value("b4-select-takelast-negative-log", TakeLog());
        Outcome("b4-select-takelast-empty", () => Show(none.Select(x => T("s", x)).TakeLast(2).ToArray()));
        Outcome("b4-takelast-first", () => Show(a.TakeLast(3).First()));
        Outcome("b4-takelast-count", () => Show(la.TakeLast(3).Count()));
        Outcome("b4-takelast-last", () => Show(a.TakeLast(3).Last()));
        Outcome("b4-takelast-elementat", () => Show(a.TakeLast(3).ElementAt(1)));
        Outcome("b4-takelast-any", () => Show(a.TakeLast(0).Any()));
        Outcome("b4-takelast-select-toarray", () => Show(a.TakeLast(3).Select(x => T("s", x)).ToArray())); Value("b4-takelast-select-toarray-log", TakeLog());
        Outcome("b4-takelast-null-source", () => Show(((int[])null!).Select(x => x).TakeLast(2).ToArray()));
    }
}
