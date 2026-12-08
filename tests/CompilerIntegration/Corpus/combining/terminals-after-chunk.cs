#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 13: Count, LongCount, Any, First, Last, ElementAt and Contains directly after Chunk. Chunk is a compiler iterator (ArrayChunkIterator over an array, EnumerableChunkIterator otherwise), not an
// Iterator<T>, so no terminal has an override for it: each enumerates it (Count.cs, AnyAll.cs, First.cs, Last.cs, ElementAt.cs, Contains.cs). A traced source logs the life of its enumerator.
// Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA13()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var empty = new List<int>();
        Outcome("bA13-count-array", () => Show(a.Chunk(3).Count()));
        Outcome("bA13-count-list", () => Show(la.Chunk(2).Count()));
        Outcome("bA13-count-empty-array", () => Show(none.Chunk(2).Count()));
        Outcome("bA13-count-empty-list", () => Show(empty.Chunk(2).Count()));
        Outcome("bA13-count-size-large", () => Show(la.Chunk(100).Count()));
        Outcome("bA13-longcount", () => Show(la.Chunk(3).LongCount()));
        Outcome("bA13-any", () => Show(a.Chunk(3).Any()));
        Outcome("bA13-any-empty", () => Show(empty.Chunk(3).Any()));
        Outcome("bA13-any-empty-array", () => Show(none.Chunk(3).Any()));
        Outcome("bA13-first-array", () => Show(a.Chunk(3).First()));
        Outcome("bA13-first-list", () => Show(la.Chunk(5).First()));
        Outcome("bA13-first-empty", () => Show(empty.Chunk(2).First()));
        Outcome("bA13-firstordefault-empty", () => Show(empty.Chunk(2).FirstOrDefault() == null));
        Outcome("bA13-last-array", () => Show(a.Chunk(3).Last()));
        Outcome("bA13-last-list", () => Show(la.Chunk(4).Last()));
        Outcome("bA13-last-exact", () => Show(la.Chunk(7).Last()));
        Outcome("bA13-last-empty", () => Show(none.Chunk(3).Last()));
        Outcome("bA13-lastordefault-empty", () => Show(empty.Chunk(3).LastOrDefault() == null));
        Outcome("bA13-elementat-array", () => Show(a.Chunk(2).ElementAt(1)));
        Outcome("bA13-elementat-list", () => Show(la.Chunk(2).ElementAt(3)));
        Outcome("bA13-elementat-out", () => Show(la.Chunk(2).ElementAt(4)));
        Outcome("bA13-elementat-negative", () => Show(la.Chunk(2).ElementAt(-1)));
        Outcome("bA13-elementatordefault-out", () => Show(a.Chunk(2).ElementAtOrDefault(9) == null));
        Outcome("bA13-contains-same-chunk", () => { var chunks = la.Chunk(3); var first = chunks.First(); return Show(chunks.Contains(first)); });
        Outcome("bA13-contains-other", () => Show(la.Chunk(3).Contains(new[] { 4, 1, 3 })));
        Outcome("bA13-size-zero", () => Show(a.Chunk(0).Count()));
        Outcome("bA13-size-negative", () => Show(la.Chunk(-1).First()));
        Outcome("bA13-null-array", () => Show(((int[])null!).Chunk(2).Count()));
        Outcome("bA13-null-list", () => Show(((List<int>)null!).Chunk(2).Any()));
        Outcome("bA13-upstream-where-count", () => Show(a.Where(x => x > 1).Chunk(2).Count()));
        Outcome("bA13-upstream-select-first", () => Show(la.Select(x => x * 2).Chunk(3).First()));
        Outcome("bA13-traced-count", () => { var t = new TracedSource<int>("t", 1, 2, 3, 4, 5); var r = Show(t.Chunk(2).Count()); return r + "|" + TakeLog(); });
        Outcome("bA13-traced-first", () => { var t = new TracedSource<int>("t", 1, 2, 3, 4, 5); var r = Show(t.Chunk(2).First()); return r + "|" + TakeLog(); });
        Outcome("bA13-traced-any", () => { var t = new TracedSource<int>("t", 1, 2, 3); var r = Show(t.Chunk(2).Any()); return r + "|" + TakeLog(); });
        Outcome("bA13-traced-last", () => { var t = new TracedSource<int>("t", 1, 2, 3, 4, 5); var r = Show(t.Chunk(2).Last()); return r + "|" + TakeLog(); });
        Outcome("bA13-traced-elementat", () => { var t = new TracedSource<int>("t", 1, 2, 3, 4, 5); var r = Show(t.Chunk(2).ElementAt(1)); return r + "|" + TakeLog(); });
        Outcome("bA13-traced-elementat-out", () => { var t = new TracedSource<int>("t", 1, 2, 3); var r = Show(t.Chunk(2).ElementAtOrDefault(5) == null); return r + "|" + TakeLog(); });
    }
}
