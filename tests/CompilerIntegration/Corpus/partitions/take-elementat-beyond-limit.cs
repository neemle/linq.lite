#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C21 (stream C): Take(n).ElementAt(k) and ElementAtOrDefault(k) with literal k >= n. Every partition iterator checks the index against its limit before it reads anything: the sequence is not enumerated and no lambda runs;
// only the source and the operands are evaluated and null-checked when the chain is built. The differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC21()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        string?[] words = { "b", "a", null };
        Outcome("c21-take-elementat-beyond", () => Show(a.Take(2).ElementAt(2))); Value("c21-take-elementat-beyond-log", TakeLog());
        Outcome("c21-take-elementat-far", () => Show(a.Take(2).ElementAt(50))); Value("c21-take-elementat-far-log", TakeLog());
        Outcome("c21-take-elementatordefault-beyond", () => Show(a.Take(2).ElementAtOrDefault(2))); Value("c21-take-elementatordefault-beyond-log", TakeLog());
        Outcome("c21-take0-elementat", () => Show(a.Take(0).ElementAt(0))); Value("c21-take0-elementat-log", TakeLog());
        Outcome("c21-take0-elementatordefault", () => Show(a.Take(0).ElementAtOrDefault(0))); Value("c21-take0-elementatordefault-log", TakeLog());
        Outcome("c21-where-take-elementat", () => Show(a.Where(x => T("w", x) > 1).Take(2).ElementAt(3))); Value("c21-where-take-elementat-log", TakeLog());
        Outcome("c21-select-take-elementatordefault", () => Show(a.Select(x => T("s", x)).Take(3).ElementAtOrDefault(3))); Value("c21-select-take-elementatordefault-log", TakeLog());
        Outcome("c21-select-where-take-elementat", () => Show(a.Select(x => T("s", x)).Where(x => T("w", x) > 1).Take(1).ElementAt(1))); Value("c21-select-where-take-elementat-log", TakeLog());
        Outcome("c21-list-take-elementat", () => Show(new List<int>(a).Take(2).ElementAt(2))); Value("c21-list-take-elementat-log", TakeLog());
        Outcome("c21-list-where-take-elementatordefault", () => Show(new List<int>(a).Where(x => T("w", x) > 1).Take(2).ElementAtOrDefault(9))); Value("c21-list-where-take-elementatordefault-log", TakeLog());
        Outcome("c21-traced-take-elementat", () => Show(new TracedSource<int>("src", 1, 2, 3).Take(2).ElementAtOrDefault(2))); Value("c21-traced-take-elementat-log", TakeLog());
        Outcome("c21-traced-where-take-elementat", () => Show(new TracedSource<int>("src", 1, 2, 3).Where(x => T("w", x) > 0).Take(2).ElementAtOrDefault(5))); Value("c21-traced-where-take-elementat-log", TakeLog());
        Outcome("c21-skip-take-elementat", () => Show(a.Skip(1).Take(2).ElementAt(2))); Value("c21-skip-take-elementat-log", TakeLog());
        Outcome("c21-take-take-elementat", () => Show(a.Take(5).Take(2).ElementAtOrDefault(2))); Value("c21-take-take-elementat-log", TakeLog());
        Outcome("c21-groupby-take-elementat", () => Show(a.GroupBy(x => T("k", x % 3)).Take(2).ElementAtOrDefault(2))); Value("c21-groupby-take-elementat-log", TakeLog());
        Outcome("c21-groupby-take-elementat-throws", () => Show(a.GroupBy(x => T("k", x % 3)).Take(2).ElementAt(2))); Value("c21-groupby-take-elementat-throws-log", TakeLog());
        Outcome("c21-groupby-result-take-elementat", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).Take(2).ElementAt(7))); Value("c21-groupby-result-take-elementat-log", TakeLog());
        Outcome("c21-join-take-elementat", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Take(2).ElementAt(2))); Value("c21-join-take-elementat-log", TakeLog());
        Outcome("c21-join-take-elementatordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 10 + y)).Take(2).ElementAtOrDefault(4))); Value("c21-join-take-elementatordefault-log", TakeLog());
        Outcome("c21-groupjoin-take-elementat", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => ys.Count()).Take(1).ElementAt(1))); Value("c21-groupjoin-take-elementat-log", TakeLog());
        Outcome("c21-leftjoin-take-elementat", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => x).Take(3).ElementAtOrDefault(3))); Value("c21-leftjoin-take-elementat-log", TakeLog());
        Outcome("c21-null-source", () => Show(((int[])null!).Take(2).ElementAt(2)));
        Outcome("c21-null-source-where", () => Show(((int[])null!).Where(x => x > 0).Take(2).ElementAtOrDefault(2)));
        Outcome("c21-join-null-inner", () => Show(a.Join((int[])null!, x => x, y => y, (x, y) => x + y).Take(2).ElementAt(2)));
        Outcome("c21-join-null-outer", () => Show(((int[])null!).Join(b, x => x, y => y, (x, y) => x + y).Take(2).ElementAt(2)));
        Outcome("c21-string-take-elementat", () => Show(words.Take(2).ElementAtOrDefault(3))); Value("c21-string-take-elementat-log", TakeLog());
        Outcome("c21-tuple-select-take-elementat", () => Show(a.Select(x => (x, x * 2)).Take(2).ElementAtOrDefault(2))); Value("c21-tuple-select-take-elementat-log", TakeLog());
        Outcome("c21-take-elementat-k-lt-n", () => Show(a.Take(5).ElementAt(2))); Value("c21-take-elementat-k-lt-n-log", TakeLog());
        Outcome("c21-orderby-take-elementat", () => Show(a.OrderBy(x => T("ok", x)).Take(2).ElementAt(2))); Value("c21-orderby-take-elementat-log", TakeLog());
        Outcome("c21-distinct-take-elementat", () => Show(a.Distinct().Take(2).ElementAtOrDefault(2))); Value("c21-distinct-take-elementat-log", TakeLog());
    }
}
