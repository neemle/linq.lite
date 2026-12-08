#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 15: several Concat calls over arrays and List<T>s directly before a terminal. Concat returns the other operand itself when one is an empty array, a ConcatIterator takes the next operand into its
// own list (ConcatNIterator), anything else makes Concat2Iterator (Concat.cs, Concat.SpeedOpt.cs). Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA15()
    {
        int[] a = { 4, 1, 3 };
        int[] b = { 9, 8 };
        int[] c = { 7 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var lb = new List<int>(b);
        var empty = new List<int>();
        Outcome("bA15-count", () => Show(a.Concat(b).Concat(c).Count()));
        Outcome("bA15-count-lists", () => Show(la.Concat(lb).Concat(empty).Concat(c).Count()));
        Outcome("bA15-count-empty-array-first", () => Show(none.Concat(b).Concat(c).Count()));
        Outcome("bA15-count-empty-array-middle", () => Show(a.Concat(none).Concat(c).Count()));
        Outcome("bA15-count-empty-array-last", () => Show(a.Concat(b).Concat(none).Count()));
        Outcome("bA15-count-all-empty", () => Show(none.Concat(none).Concat(none).Count()));
        Outcome("bA15-longcount", () => Show(a.Concat(b).Concat(c).LongCount()));
        Outcome("bA15-any", () => Show(none.Concat(empty).Concat(none).Any()));
        Outcome("bA15-any-lists", () => Show(empty.Concat(empty).Concat(empty).Any()));
        Outcome("bA15-any-true", () => Show(empty.Concat(empty).Concat(c).Any()));
        Outcome("bA15-first", () => Show(a.Concat(b).Concat(c).First()));
        Outcome("bA15-first-skips-empty-lists", () => Show(empty.Concat(empty).Concat(c).First()));
        Outcome("bA15-first-none", () => Show(empty.Concat(empty).Concat(new List<int>()).FirstOrDefault()));
        Outcome("bA15-first-throws", () => Show(empty.Concat(empty).Concat(new List<int>()).First()));
        Outcome("bA15-last", () => Show(a.Concat(b).Concat(c).Last()));
        Outcome("bA15-last-skips-empty", () => Show(a.Concat(b).Concat(empty).Last()));
        Outcome("bA15-last-first-only", () => Show(la.Concat(empty).Concat(empty).Last()));
        Outcome("bA15-last-throws", () => Show(empty.Concat(empty).Concat(empty).Last()));
        Outcome("bA15-elementat", () => Show(a.Concat(b).Concat(c).ElementAt(4)));
        Outcome("bA15-elementat-last", () => Show(a.Concat(b).Concat(c).ElementAt(5)));
        Outcome("bA15-elementat-out", () => Show(a.Concat(b).Concat(c).ElementAt(6)));
        Outcome("bA15-elementat-negative", () => Show(a.Concat(b).Concat(c).ElementAt(-1)));
        Outcome("bA15-elementatordefault-out", () => Show(la.Concat(lb).Concat(c).ElementAtOrDefault(60)));
        Outcome("bA15-elementat-empty-array-first", () => Show(none.Concat(b).Concat(c).ElementAt(2)));
        Outcome("bA15-elementat-single", () => Show(none.Concat(none).Concat(c).ElementAt(0)));
        Outcome("bA15-elementat-single-out", () => Show(none.Concat(none).Concat(c).ElementAt(1)));
        Outcome("bA15-contains", () => Show(a.Concat(b).Concat(c).Contains(7)));
        Outcome("bA15-contains-no", () => Show(a.Concat(b).Concat(c).Contains(100)));
        Outcome("bA15-contains-single", () => Show(none.Concat(c).Concat(none).Contains(7)));
        Outcome("bA15-toarray", () => Show(a.Concat(b).Concat(c).ToArray()));
        Outcome("bA15-toarray-lists", () => Show(la.Concat(lb).Concat(empty).Concat(c).ToArray()));
        Outcome("bA15-toarray-empty-lists", () => Show(empty.Concat(empty).Concat(empty).ToArray()));
        Outcome("bA15-toarray-single-is-copy", () => Show(ReferenceEquals(a.Concat(none).Concat(none).ToArray(), a)));
        Outcome("bA15-toarray-four", () => Show(a.Concat(b).Concat(c).Concat(a).ToArray()));
        Outcome("bA15-tolist", () => Show(a.Concat(b).Concat(c).ToList()));
        Outcome("bA15-tolist-empty", () => Show(none.Concat(none).Concat(none).ToList()));
        Outcome("bA15-tolist-mixed", () => Show(la.Concat(b).Concat(lb).ToList()));
        Outcome("bA15-null-first", () => Show(((int[])null!).Concat(b).Concat(c).Count()));
        Outcome("bA15-null-second", () => Show(a.Concat((int[])null!).Concat(c).Count()));
        Outcome("bA15-null-third", () => Show(a.Concat(b).Concat((List<int>)null!).ToArray()));
        Outcome("bA15-strings", () => Show(new[] { "a" }.Concat(new[] { "b" }).Concat(new List<string> { "c" }).Last()));
    }
}
