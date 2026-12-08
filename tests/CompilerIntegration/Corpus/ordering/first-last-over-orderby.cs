#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C4 (stream C): First, FirstOrDefault, Last and LastOrDefault over OrderBy and ThenBy, with Where and Select stages in front. The BCL (OrderedEnumerable.SpeedOpt.cs, v10.0.0) scans once with a CachingComparer chain: the first element
// sets every key, each later element compares level by level and a ThenBy key selector runs only when the earlier levels tie. Every row prints the result (or the exception) and the log of every traced lambda; the differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC4()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        var la = new List<int>(a);
        string?[] words = { "b", "B", null, "a", "bb", "a", null };
        Outcome("c4-ob-tb-first", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).First())); Value("c4-ob-tb-first-log", TakeLog());
        Outcome("c4-ob-tbd-first", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenByDescending(x => T("k2", x)).First())); Value("c4-ob-tbd-first-log", TakeLog());
        Outcome("c4-obd-tb-first", () => Show(a.OrderByDescending(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).First())); Value("c4-obd-tb-first-log", TakeLog());
        Outcome("c4-ob-tb-last", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Last())); Value("c4-ob-tb-last-log", TakeLog());
        Outcome("c4-ob-tbd-last", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenByDescending(x => T("k2", x)).Last())); Value("c4-ob-tbd-last-log", TakeLog());
        Outcome("c4-ob-tb-tb-first", () => Show(a.OrderBy(x => T("k1", x % 2)).ThenBy(x => T("k2", x % 3)).ThenBy(x => T("k3", x)).First())); Value("c4-ob-tb-tb-first-log", TakeLog());
        Outcome("c4-ob-tb-tb-last", () => Show(a.OrderBy(x => T("k1", x % 2)).ThenBy(x => T("k2", x % 3)).ThenByDescending(x => T("k3", x)).Last())); Value("c4-ob-tb-tb-last-log", TakeLog());
        Outcome("c4-ob-tb-firstordefault", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).FirstOrDefault())); Value("c4-ob-tb-firstordefault-log", TakeLog());
        Outcome("c4-ob-tb-firstordefault-default", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).FirstOrDefault(-1))); Value("c4-ob-tb-firstordefault-default-log", TakeLog());
        Outcome("c4-ob-tb-lastordefault", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).LastOrDefault())); Value("c4-ob-tb-lastordefault-log", TakeLog());
        Outcome("c4-ob-tb-lastordefault-default", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).LastOrDefault(-1))); Value("c4-ob-tb-lastordefault-default-log", TakeLog());
        Outcome("c4-ob-tb-last-pred", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Last(x => T("p", x) > 1))); Value("c4-ob-tb-last-pred-log", TakeLog());
        Outcome("c4-ob-tb-last-pred-none", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Last(x => T("p", x) > 100))); Value("c4-ob-tb-last-pred-none-log", TakeLog());
        Outcome("c4-ob-tb-lastordefault-pred", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).LastOrDefault(x => T("p", x) > 1, -1))); Value("c4-ob-tb-lastordefault-pred-log", TakeLog());
        Outcome("c4-ob-tb-lastordefault-pred-none", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).LastOrDefault(x => T("p", x) > 100))); Value("c4-ob-tb-lastordefault-pred-none-log", TakeLog());
        Outcome("c4-ob-tb-empty-first", () => Show(Array.Empty<int>().OrderBy(x => T("k1", x)).ThenBy(x => T("k2", x)).First())); Value("c4-ob-tb-empty-first-log", TakeLog());
        Outcome("c4-ob-tb-empty-last", () => Show(Array.Empty<int>().OrderBy(x => T("k1", x)).ThenBy(x => T("k2", x)).Last())); Value("c4-ob-tb-empty-last-log", TakeLog());
        Outcome("c4-ob-tb-empty-firstordefault", () => Show(Array.Empty<int>().OrderBy(x => T("k1", x)).ThenBy(x => T("k2", x)).FirstOrDefault())); Value("c4-ob-tb-empty-firstordefault-log", TakeLog());
        Outcome("c4-ob-tb-single", () => Show(new[] { 7 }.OrderBy(x => T("k1", x)).ThenBy(x => T("k2", x)).First())); Value("c4-ob-tb-single-log", TakeLog());
        Outcome("c4-list-ob-tb-first", () => Show(la.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).First())); Value("c4-list-ob-tb-first-log", TakeLog());
        Outcome("c4-list-ob-tb-last", () => Show(la.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Last())); Value("c4-list-ob-tb-last-log", TakeLog());
        Outcome("c4-traced-ob-tb-first", () => Show(new TracedSource<int>("src", 3, 1, 2, 1).OrderBy(x => T("k1", x % 2)).ThenBy(x => T("k2", x)).First())); Value("c4-traced-ob-tb-first-log", TakeLog());
        Outcome("c4-traced-ob-tb-last", () => Show(new TracedSource<int>("src", 3, 1, 2, 1).OrderBy(x => T("k1", x % 2)).ThenBy(x => T("k2", x)).Last())); Value("c4-traced-ob-tb-last-log", TakeLog());
        Outcome("c4-where-ob-first", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).First())); Value("c4-where-ob-first-log", TakeLog());
        Outcome("c4-where-ob-last", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).Last())); Value("c4-where-ob-last-log", TakeLog());
        Outcome("c4-where-ob-tb-first", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).First())); Value("c4-where-ob-tb-first-log", TakeLog());
        Outcome("c4-where-ob-tb-last", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).ThenByDescending(x => T("k2", x)).Last())); Value("c4-where-ob-tb-last-log", TakeLog());
        Outcome("c4-select-ob-first", () => Show(a.Select(x => T("s", x * 2)).OrderByDescending(x => T("k1", x % 5)).First())); Value("c4-select-ob-first-log", TakeLog());
        Outcome("c4-select-ob-last", () => Show(a.Select(x => T("s", x * 2)).OrderByDescending(x => T("k1", x % 5)).Last())); Value("c4-select-ob-last-log", TakeLog());
        Outcome("c4-where-select-ob-tb-first", () => Show(a.Where(x => T("w", x) > 1).Select(x => T("s", x * 2)).OrderBy(x => T("k1", x % 4)).ThenBy(x => T("k2", -x)).First())); Value("c4-where-select-ob-tb-first-log", TakeLog());
        Outcome("c4-where-select-ob-tb-last", () => Show(a.Where(x => T("w", x) > 1).Select(x => T("s", x * 2)).OrderBy(x => T("k1", x % 4)).ThenBy(x => T("k2", -x)).Last(x => T("p", x) > 4))); Value("c4-where-select-ob-tb-last-log", TakeLog());
        Outcome("c4-where-ob-empty-first", () => Show(a.Where(x => x > 100).OrderBy(x => T("k1", x)).First())); Value("c4-where-ob-empty-first-log", TakeLog());
        Outcome("c4-where-ob-empty-last", () => Show(a.Where(x => x > 100).OrderBy(x => T("k1", x)).Last())); Value("c4-where-ob-empty-last-log", TakeLog());
        Outcome("c4-where-ob-empty-lastordefault", () => Show(a.Where(x => x > 100).OrderBy(x => T("k1", x)).LastOrDefault(-5))); Value("c4-where-ob-empty-lastordefault-log", TakeLog());
        Outcome("c4-string-keys-first", () => Show(words.OrderBy(x => x).ThenBy(x => x?.Length).First())); Value("c4-string-keys-first-log", TakeLog());
        Outcome("c4-string-keys-last", () => Show(words.OrderBy(x => x).ThenBy(x => x?.Length).Last())); Value("c4-string-keys-last-log", TakeLog());
        Outcome("c4-string-keys-first-nonnull", () => Show(words.Where(x => x != null).OrderBy(x => x!.Length).ThenBy(x => x).First())); Value("c4-string-keys-first-nonnull-log", TakeLog());
        Outcome("c4-string-keys-last-nonnull", () => Show(words.Where(x => x != null).OrderBy(x => x!.Length).ThenByDescending(x => x).Last())); Value("c4-string-keys-last-nonnull-log", TakeLog());
        Outcome("c4-ob-tb-first-key-throws", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => x == 3 ? throw new InvalidOperationException("k2") : x).First())); Value("c4-ob-tb-first-key-throws-log", TakeLog());
        Outcome("c4-ob-first-key-throws", () => Show(a.OrderBy(x => x == 3 ? throw new InvalidOperationException("k1") : x).ThenBy(x => x).Last())); Value("c4-ob-first-key-throws-log", TakeLog());
        Outcome("c4-ob-tb-null-source", () => Show(((int[])null!).OrderBy(x => x).ThenBy(x => x).First()));
        Outcome("c4-ob-tb-null-key", () => Show(a.OrderBy((Func<int, int>)null!).ThenBy(x => x).First()));
        Outcome("c4-where-ob-last-pred-throws", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).Last(x => x == 14 ? throw new InvalidOperationException("p") : true))); Value("c4-where-ob-last-pred-throws-log", TakeLog());
    }
}
