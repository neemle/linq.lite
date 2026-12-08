#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 12: the terminals the BCL answers from Concat2Iterator (Concat.SpeedOpt.cs) directly after a Concat of two arrays or List<T>s. Concat returns the other operand itself when one of them is an empty
// array (the terminal then runs on that operand); an empty List<T> is no such shortcut. Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA12()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 9, 8 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var lb = new List<int>(b);
        var empty = new List<int>();
        Outcome("bA12-count-arrays", () => Show(a.Concat(b).Count()));
        Outcome("bA12-count-array-list", () => Show(a.Concat(lb).Count()));
        Outcome("bA12-count-lists", () => Show(la.Concat(lb).Count()));
        Outcome("bA12-count-empty-first", () => Show(none.Concat(b).Count()));
        Outcome("bA12-count-empty-second", () => Show(a.Concat(none).Count()));
        Outcome("bA12-count-both-empty", () => Show(none.Concat(none).Count()));
        Outcome("bA12-count-empty-list", () => Show(empty.Concat(lb).Count()));
        Outcome("bA12-longcount", () => Show(la.Concat(b).LongCount()));
        Outcome("bA12-longcount-empty", () => Show(none.Concat(empty).LongCount()));
        Outcome("bA12-any", () => Show(a.Concat(b).Any()));
        Outcome("bA12-any-empty-lists", () => Show(empty.Concat(new List<int>()).Any()));
        Outcome("bA12-any-empty-arrays", () => Show(none.Concat(none).Any()));
        Outcome("bA12-first", () => Show(a.Concat(b).First()));
        Outcome("bA12-first-empty-list-first", () => Show(empty.Concat(lb).First()));
        Outcome("bA12-first-empty-array-first", () => Show(none.Concat(b).First()));
        Outcome("bA12-first-none", () => Show(empty.Concat(new List<int>()).First()));
        Outcome("bA12-firstordefault-none", () => Show(none.Concat(none).FirstOrDefault()));
        Outcome("bA12-last", () => Show(a.Concat(b).Last()));
        Outcome("bA12-last-empty-second-list", () => Show(la.Concat(empty).Last()));
        Outcome("bA12-last-empty-second-array", () => Show(la.Concat(none).Last()));
        Outcome("bA12-last-none", () => Show(empty.Concat(new List<int>()).Last()));
        Outcome("bA12-lastordefault-none", () => Show(none.Concat(empty).LastOrDefault()));
        Outcome("bA12-elementat-first", () => Show(a.Concat(b).ElementAt(3)));
        Outcome("bA12-elementat-second", () => Show(a.Concat(b).ElementAt(8)));
        Outcome("bA12-elementat-boundary", () => Show(a.Concat(b).ElementAt(7)));
        Outcome("bA12-elementat-out", () => Show(a.Concat(b).ElementAt(9)));
        Outcome("bA12-elementat-negative", () => Show(a.Concat(b).ElementAt(-1)));
        Outcome("bA12-elementatordefault-out", () => Show(la.Concat(lb).ElementAtOrDefault(30)));
        Outcome("bA12-elementat-empty-first-out", () => Show(none.Concat(b).ElementAt(5)));
        Outcome("bA12-elementat-empty-first-negative", () => Show(none.Concat(b).ElementAt(-5)));
        Outcome("bA12-elementat-empty-second", () => Show(a.Concat(none).ElementAt(2)));
        Outcome("bA12-elementatordefault-empty-second-out", () => Show(a.Concat(none).ElementAtOrDefault(70)));
        Outcome("bA12-elementat-lists", () => Show(la.Concat(lb).ElementAt(8)));
        Outcome("bA12-contains-first", () => Show(a.Concat(b).Contains(14)));
        Outcome("bA12-contains-second", () => Show(la.Concat(lb).Contains(8)));
        Outcome("bA12-contains-no", () => Show(a.Concat(b).Contains(100)));
        Outcome("bA12-contains-empty-first", () => Show(none.Concat(b).Contains(9)));
        Outcome("bA12-toarray", () => Show(a.Concat(b).ToArray()));
        Outcome("bA12-toarray-lists", () => Show(la.Concat(lb).ToArray()));
        Outcome("bA12-toarray-empty-first", () => Show(none.Concat(b).ToArray()));
        Outcome("bA12-toarray-empty-second-same-instance", () => Show(ReferenceEquals(a.Concat(none).ToArray(), a)));
        Outcome("bA12-toarray-both-empty", () => Show(none.Concat(empty).ToArray()));
        Outcome("bA12-tolist", () => Show(a.Concat(b).ToList()));
        Outcome("bA12-tolist-lists", () => Show(la.Concat(lb).ToList()));
        Outcome("bA12-tolist-empty-second", () => Show(a.Concat(none).ToList()));
        Outcome("bA12-tolist-empty-lists", () => Show(empty.Concat(new List<int>()).ToList()));
        Outcome("bA12-null-first", () => Show(((int[])null!).Concat(b).Count()));
        Outcome("bA12-null-second", () => Show(a.Concat((int[])null!).First()));
        Outcome("bA12-null-both", () => Show(((List<int>)null!).Concat((List<int>)null!).ToArray()));
        Outcome("bA12-strings", () => Show(new[] { "a", "b" }.Concat(new List<string> { "c" }).Last()));
        Outcome("bA12-order-of-arguments", () => { var log = new List<string>(); int[] First() { log.Add("f"); return a; } List<int> Second() { log.Add("s"); return lb; } var r = Show(First().Concat(Second()).Count()); return r + "|" + string.Join(",", log); });
    }
}
