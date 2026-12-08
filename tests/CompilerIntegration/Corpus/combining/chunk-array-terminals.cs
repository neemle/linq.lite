#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 32: Chunk over an array before Count, Any, First, Last, ElementAt and Contains, and Select calls after the Chunk before Any, First, Single, Contains, ToHashSet, MinBy and MaxBy. ArrayChunkIterator (Chunk.cs) is a
// compiler iterator over a non-empty array (an empty one is the empty array): each chunk is the slice of the array that starts where the last one ended, copied with ReadOnlySpan.ToArray; no Iterator<T> override answers anything for
// it, so every terminal enumerates it, and a Select over it (IEnumerableSelectIterator) asks for the first element for Any. The logged selector calls are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA32(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : "Exception") + "|" + TakeLog(); }
    }
    static string Chunks32(IEnumerable<int[]> chunks) => string.Join("/", chunks.Select(c => string.Join(",", c)));
    static int LenA32(int[] c) { FamilyLog.Log.Add("l" + c.Length); return c.Length; }

    [CorpusEntry] static void BatchA32()
    {
        int[] a = { 3, 1, 2, 4, 5, 6, 7 };
        int[] one = { 9 };
        int[] none = Array.Empty<int>();
        Value("bA32-count", CallsA32(() => a.Chunk(3).Count()));
        Value("bA32-count-size-one", CallsA32(() => a.Chunk(1).Count()));
        Value("bA32-count-size-exact", CallsA32(() => a.Chunk(7).Count()));
        Value("bA32-count-size-larger", CallsA32(() => a.Chunk(50).Count()));
        Value("bA32-count-empty", CallsA32(() => none.Chunk(3).Count()));
        Value("bA32-count-size-zero", CallsA32(() => a.Chunk(0).Count()));
        Value("bA32-count-size-negative-empty", CallsA32(() => none.Chunk(-1).Count()));
        Value("bA32-count-null", CallsA32(() => ((int[])null!).Chunk(2).Count()));
        Value("bA32-longcount", CallsA32(() => a.Chunk(2).LongCount()));
        Value("bA32-any", CallsA32(() => a.Chunk(3).Any()));
        Value("bA32-any-empty", CallsA32(() => none.Chunk(3).Any()));
        Value("bA32-first", CallsA32(() => Chunks32(new[] { a.Chunk(3).First() })));
        Value("bA32-first-empty", CallsA32(() => a.Chunk(3).Skip(9).First()));
        Value("bA32-firstordefault-empty", CallsA32(() => none.Chunk(3).FirstOrDefault() == null));
        Value("bA32-last", CallsA32(() => Chunks32(new[] { a.Chunk(3).Last() })));
        Value("bA32-last-one", CallsA32(() => Chunks32(new[] { one.Chunk(4).Last() })));
        Value("bA32-lastordefault-empty", CallsA32(() => none.Chunk(2).LastOrDefault() == null));
        Value("bA32-elementat", CallsA32(() => Chunks32(new[] { a.Chunk(3).ElementAt(1) })));
        Value("bA32-elementat-last", CallsA32(() => Chunks32(new[] { a.Chunk(3).ElementAt(2) })));
        Value("bA32-elementat-out", CallsA32(() => a.Chunk(3).ElementAt(3).Length));
        Value("bA32-elementat-negative", CallsA32(() => a.Chunk(3).ElementAt(-1).Length));
        Value("bA32-elementatordefault-out", CallsA32(() => a.Chunk(3).ElementAtOrDefault(9) == null));
        Value("bA32-contains", CallsA32(() => a.Chunk(3).Contains(a)));
        Value("bA32-select-count", CallsA32(() => a.Chunk(3).Select(c => LenA32(c)).Count()));
        Value("bA32-select-any", CallsA32(() => a.Chunk(3).Select(c => LenA32(c)).Any()));
        Value("bA32-select-any-empty", CallsA32(() => none.Chunk(3).Select(c => LenA32(c)).Any()));
        Value("bA32-select-first", CallsA32(() => a.Chunk(3).Select(c => LenA32(c)).First()));
        Value("bA32-select-firstordefault-default", CallsA32(() => none.Chunk(3).Select(c => LenA32(c)).FirstOrDefault(-1)));
        Value("bA32-select-single", CallsA32(() => one.Chunk(3).Select(c => LenA32(c)).Single()));
        Value("bA32-select-single-many", CallsA32(() => a.Chunk(3).Select(c => LenA32(c)).Single()));
        Value("bA32-select-singleordefault-empty", CallsA32(() => none.Chunk(3).Select(c => LenA32(c)).SingleOrDefault()));
        Value("bA32-select-contains", CallsA32(() => a.Chunk(3).Select(c => LenA32(c)).Contains(1)));
        Value("bA32-select-contains-comparer", CallsA32(() => a.Chunk(3).Select(c => LenA32(c)).Contains(2, EqualityComparer<int>.Default)));
        Value("bA32-select-tohashset", CallsA32(() => a.Chunk(2).Select(c => LenA32(c)).ToHashSet().Count));
        Value("bA32-select-minby", CallsA32(() => a.Chunk(3).Select(c => LenA32(c)).MinBy(v => v % 2)));
        Value("bA32-select-maxby", CallsA32(() => a.Chunk(3).Select(c => LenA32(c)).MaxBy(v => v % 2)));
        Value("bA32-select-select-any", CallsA32(() => a.Chunk(3).Select(c => LenA32(c)).Select(v => v + 1).Any()));
        Value("bA32-chunk-where-count", CallsA32(() => a.Where(x => x > 1).Chunk(2).Count()));
        Value("bA32-chunk-sum-lengths", CallsA32(() => a.Chunk(3).Sum(c => LenA32(c))));
        Value("bA32-chunk-toarray", CallsA32(() => Chunks32(a.Chunk(3).ToArray())));
    }
}
