#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 3: DefaultIfEmpty and Chunk in the middle of a chain. DefaultIfEmptyIterator creates the enumerator on the first MoveNext, yields the default value for an empty source and keeps the enumerator until the
// next MoveNext; EnumerableChunkIterator yields a full chunk at once and the trimmed last one when the source ends, ArrayChunkIterator slices an array. A traced source logs the life of its enumerator,
// so the moment of GetEnumerator and Dispose is part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA3()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        var list = new List<int>(a);
        var empty = new List<int>();
        int[] none = Array.Empty<int>();
        Outcome("bA3-die-where", () => Show(a.DefaultIfEmpty().Where(x => x > 1).ToArray()));
        Outcome("bA3-die-empty-where", () => Show(none.DefaultIfEmpty().Where(x => x == 0).ToArray()));
        Outcome("bA3-die-empty-value", () => Show(none.DefaultIfEmpty(7).Where(x => true).ToList()));
        Outcome("bA3-die-list-empty-value", () => Show(empty.DefaultIfEmpty(7).Where(x => true).ToArray()));
        Outcome("bA3-die-list-where", () => Show(list.DefaultIfEmpty(7).Where(x => x > 3).ToArray()));
        Outcome("bA3-die-upstream-filters-all", () => Show(a.Where(x => x > 100).DefaultIfEmpty(-1).Where(x => true).ToArray()));
        Outcome("bA3-die-upstream-passes", () => Show(a.Where(x => x > 3).DefaultIfEmpty(-1).Where(x => true).ToArray()));
        Outcome("bA3-die-upstream-select", () => Show(list.Select(x => x * 2).DefaultIfEmpty(-1).Where(x => x > 2).ToArray()));
        Outcome("bA3-die-take", () => Show(empty.DefaultIfEmpty(7).Take(1).ToArray()));
        Outcome("bA3-die-skip", () => Show(list.DefaultIfEmpty(7).Skip(5).ToArray()));
        Outcome("bA3-die-sum", () => Show(empty.DefaultIfEmpty(7).Select(x => x * 2).Sum()));
        Outcome("bA3-die-count-where", () => Show(empty.DefaultIfEmpty().Where(x => true).Count()));
        Outcome("bA3-die-first-pred", () => Show(empty.DefaultIfEmpty(3).Where(x => true).First(x => x == 3)));
        Outcome("bA3-die-ref-null", () => Show(new List<string?>().DefaultIfEmpty().Where(x => true).Select(x => x == null).ToArray()));
        Outcome("bA3-die-null-source", () => Show(((List<int>)null!).DefaultIfEmpty().Where(x => true).ToArray()));
        Outcome("bA3-die-traced-empty", () => { var t = new TracedSource<int>("t"); var log = new List<string>(); var r = Show(t.DefaultIfEmpty(7).Where(x => { log.Add("w" + x); return true; }).ToArray()); return r + "|" + string.Join(",", log) + "|" + TakeLog(); });
        Outcome("bA3-die-traced-nonempty", () => { var t = new TracedSource<int>("t", 1, 2); var r = Show(t.DefaultIfEmpty(7).Where(x => true).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA3-die-traced-first", () => { var t = new TracedSource<int>("t"); var r = Show(t.DefaultIfEmpty(7).Where(x => true).First()); return r + "|" + TakeLog(); });
        Outcome("bA3-die-traced-upstream-empty", () => { var t = new TracedSource<int>("t", 1, 2); var log = new List<string>(); var r = Show(t.Where(x => x > 5).DefaultIfEmpty(7).Where(x => { log.Add("w" + x); return true; }).ToArray()); return r + "|" + string.Join(",", log) + "|" + TakeLog(); });
        Outcome("bA3-chunk-where", () => Show(a.Chunk(3).Where(c => c.Length > 1).Select(c => string.Join("+", c)).ToArray()));
        Outcome("bA3-chunk-sum", () => Show(a.Chunk(2).Select(c => c.Sum()).Sum()));
        Outcome("bA3-chunk-select-toarray", () => Show(a.Chunk(3).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-list", () => Show(list.Chunk(3).Where(c => c.Length > 0).Select(c => c[0]).ToArray()));
        Outcome("bA3-chunk-size-one", () => Show(list.Chunk(1).Where(c => true).Select(c => c[0]).ToList()));
        Outcome("bA3-chunk-exact", () => Show(list.Chunk(7).Where(c => true).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-larger", () => Show(list.Chunk(100).Where(c => true).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-grows", () => Show(Enumerable.Range(0, 23).ToList().Chunk(9).Where(c => true).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-empty-list", () => Show(empty.Chunk(3).Where(c => true).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-empty-array", () => Show(none.Chunk(3).Where(c => true).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-size-zero", () => Show(list.Chunk(0).Where(c => true).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-size-negative", () => Show(a.Chunk(-2).Where(c => true).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-null-source", () => Show(((List<int>)null!).Chunk(2).Where(c => true).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-take", () => Show(list.Chunk(2).Take(2).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-skip", () => Show(list.Chunk(2).Skip(1).Where(c => true).Select(c => c.Length).ToArray()));
        Outcome("bA3-chunk-upstream-where", () => Show(list.Where(x => x > 1).Chunk(2).Where(c => true).Select(c => string.Join("+", c)).ToArray()));
        Outcome("bA3-chunk-first-pred", () => Show(list.Chunk(3).Where(c => true).First(c => c.Length == 1).Length));
        Outcome("bA3-chunk-count-predicate", () => Show(list.Chunk(3).Where(c => true).Count(c => c.Length > 1)));
        Outcome("bA3-chunk-toarray-where", () => Show(list.Chunk(3).Where(c => c.Length > 1).ToArray().Length));
        Outcome("bA3-chunk-traced", () => { var t = new TracedSource<int>("t", 1, 2, 3, 4, 5); var log = new List<string>(); var r = Show(t.Chunk(2).Where(c => { log.Add("c" + c.Length); return true; }).ToArray().Length); return r + "|" + string.Join(",", log) + "|" + TakeLog(); });
        Outcome("bA3-chunk-traced-take", () => { var t = new TracedSource<int>("t", 1, 2, 3, 4, 5); var r = Show(t.Chunk(2).Take(1).ToArray().Length); return r + "|" + TakeLog(); });
        Outcome("bA3-chunk-traced-first", () => { var t = new TracedSource<int>("t", 1, 2, 3, 4, 5); var r = Show(t.Chunk(2).Where(c => true).First()); return r + "|" + TakeLog(); });
        Outcome("bA3-chunk-list-grows", () => { var l = new List<int>(a); return Show(l.Chunk(2).Where(c => { if (l.Count < 10) l.Add(1); return true; }).Select(c => c.Length).ToArray()); });
    }
}
