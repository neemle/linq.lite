#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 14: ToDictionary directly after Append, Prepend, DefaultIfEmpty, Concat and Chunk over an array or a List<T>. The BCL asks the iterator for its cheap count (TryGetNonEnumeratedCount: the count of the
// source plus the items, the count of the source, the sum of both operands, none for Chunk) and sizes the table with it; a count of zero is the empty dictionary. The key and element selector calls, the duplicate key
// exception and the order of the pairs are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string PairsA14(Dictionary<int, int> d) => string.Join(",", d.Select(p => p.Key + "=" + p.Value));

    [CorpusEntry] static void BatchA14()
    {
        int[] a = { 4, 1, 3, 2, 14 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var empty = new List<int>();
        int[] b = { 7, 8 };
        var lb = new List<int>(b);
        Outcome("bA14-append", () => Show(PairsA14(a.Append(5).ToDictionary(x => x, x => x * 10))));
        Outcome("bA14-append-key-only", () => Show(string.Join(",", a.Append(5).ToDictionary(x => x).Keys)));
        Outcome("bA14-prepend-list", () => Show(PairsA14(la.Prepend(0).ToDictionary(x => x, x => x + 1))));
        Outcome("bA14-three", () => Show(PairsA14(la.Prepend(0).Append(9).Prepend(-1).ToDictionary(x => x, x => x))));
        Outcome("bA14-duplicate", () => Show(PairsA14(a.Append(4).ToDictionary(x => x, x => x))));
        Outcome("bA14-comparer", () => Show(PairsA14(a.Append(5).ToDictionary(x => x % 3, x => x, EqualityComparer<int>.Default))));
        Outcome("bA14-key-calls", () => { var calls = new List<int>(); var r = Show(PairsA14(la.Append(5).ToDictionary(x => { calls.Add(x); return x; }, x => x))); return r + "|" + string.Join(",", calls); });
        Outcome("bA14-defaultifempty-array", () => Show(PairsA14(a.DefaultIfEmpty().ToDictionary(x => x, x => x * 2))));
        Outcome("bA14-defaultifempty-empty-array", () => Show(PairsA14(none.DefaultIfEmpty(5).ToDictionary(x => x, x => x * 2))));
        Outcome("bA14-defaultifempty-empty-list", () => Show(PairsA14(empty.DefaultIfEmpty(6).ToDictionary(x => x, x => x))));
        Outcome("bA14-defaultifempty-list", () => Show(PairsA14(la.DefaultIfEmpty().ToDictionary(x => x, x => x))));
        Outcome("bA14-concat", () => Show(PairsA14(a.Concat(b).ToDictionary(x => x, x => x * 3))));
        Outcome("bA14-concat-lists", () => Show(PairsA14(la.Concat(lb).ToDictionary(x => x, x => x))));
        Outcome("bA14-concat-empty-lists", () => Show(PairsA14(empty.Concat(new List<int>()).ToDictionary(x => x, x => x))));
        Outcome("bA14-concat-empty-first", () => Show(PairsA14(none.Concat(b).ToDictionary(x => x, x => x))));
        Outcome("bA14-concat-empty-second", () => Show(PairsA14(a.Concat(none).ToDictionary(x => x, x => x))));
        Outcome("bA14-concat-duplicate", () => Show(PairsA14(a.Concat(a).ToDictionary(x => x, x => x))));
        Outcome("bA14-concat-non-collection", () => Show(PairsA14(a.Concat(b.Select(x => x + 1)).ToDictionary(x => x, x => x))));
        Outcome("bA14-concat-traced", () => { var t = new TracedSource<int>("t", 1, 2); var r = Show(PairsA14(a.Concat(t).ToDictionary(x => x + 100, x => x))); return r + "|" + TakeLog(); });
        Outcome("bA14-chunk", () => Show(string.Join(",", a.Chunk(2).ToDictionary(c => c[0], c => c.Length).Select(p => p.Key + "=" + p.Value))));
        Outcome("bA14-chunk-list", () => Show(string.Join(",", la.Chunk(2).ToDictionary(c => c.Length * 100 + c[0]).Keys)));
        Outcome("bA14-chunk-duplicate", () => Show(string.Join(",", a.Chunk(1).ToDictionary(c => 1, c => c.Length).Keys)));
        Outcome("bA14-null-key", () => Show(PairsA14(new List<string?> { "a" }.Append(null).ToDictionary(x => 1, x => 2))));
        Outcome("bA14-null-source", () => Show(PairsA14(((int[])null!).Append(1).ToDictionary(x => x, x => x))));
        Outcome("bA14-null-selector", () => Show(PairsA14(a.Append(1).ToDictionary((Func<int, int>)null!, x => x))));
    }
}
