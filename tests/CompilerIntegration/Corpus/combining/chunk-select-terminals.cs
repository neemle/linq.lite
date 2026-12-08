#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 38: Chunk, then Select, then Last, ElementAt or ToDictionary (and the other terminals the Select iterator over a compiler iterator answers). The Select over Chunk is IEnumerableSelectIterator: Last and ElementAt
// enumerate the chunks and run the selector on the one they pick only, ToDictionary asks for no cheap count. The calls of the selectors are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA38(Func<object?> action)
    {
        FamilyLog.Log.Clear();
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + string.Join(",", FamilyLog.Log); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentException ? "ArgumentException" : "Exception") + "|" + string.Join(",", FamilyLog.Log); }
    }
    static string Join38<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));
    static int SA38(int[] c) { FamilyLog.Log.Add("s" + c.Length); return c.Sum(); }
    static bool WA38(int x) { FamilyLog.Log.Add("w" + x); return x > 2; }

    [CorpusEntry] static void BatchA38()
    {
        int[] a = { 3, 1, 2, 4, 5, 6, 7 };
        int[] one = { 3 };
        int[] none = Array.Empty<int>();
        var list = new List<int> { 3, 1, 2, 4, 5, 6, 7 };
        var coll = new TracedCollection<int>("c", 3, 1, 2, 4, 5);
        var tlist = new TracedList<int>("l", 3, 1, 2, 4, 5);
        Value("bA38-array-last", CallsA38(() => a.Chunk(3).Select(c => SA38(c)).Last()));
        Value("bA38-array-lastordefault", CallsA38(() => a.Chunk(3).Select(c => SA38(c)).LastOrDefault()));
        Value("bA38-array-elementat1", CallsA38(() => a.Chunk(3).Select(c => SA38(c)).ElementAt(1)));
        Value("bA38-array-elementat-past", CallsA38(() => a.Chunk(3).Select(c => SA38(c)).ElementAt(9)));
        Value("bA38-array-elementat-neg", CallsA38(() => a.Chunk(3).Select(c => SA38(c)).ElementAt(-1)));
        Value("bA38-array-elementatordefault", CallsA38(() => a.Chunk(2).Select(c => SA38(c)).ElementAtOrDefault(2)));
        Value("bA38-array-todictionary", CallsA38(() => a.Chunk(3).Select(c => SA38(c)).ToDictionary(x => x).Count));
        Value("bA38-array-todictionary-kv", CallsA38(() => a.Chunk(2).Select(c => SA38(c)).ToDictionary(x => x, x => x + 1).Count));
        Value("bA38-array-todictionary-chunk-key", CallsA38(() => a.Chunk(2).ToDictionary(c => c.Length).Count));
        Value("bA38-array-select-select-last", CallsA38(() => a.Chunk(2).Select(c => SA38(c)).Select(x => x * 2).Last()));
        Value("bA38-array-last-pred", CallsA38(() => a.Chunk(2).Select(c => SA38(c)).Last(x => x > 4)));
        Value("bA38-array-count", CallsA38(() => a.Chunk(2).Select(c => SA38(c)).Count()));
        Value("bA38-array-first", CallsA38(() => a.Chunk(2).Select(c => SA38(c)).First()));
        Value("bA38-one-last", CallsA38(() => one.Chunk(3).Select(c => SA38(c)).Last()));
        Value("bA38-one-lastordefault", CallsA38(() => one.Chunk(3).Select(c => SA38(c)).LastOrDefault()));
        Value("bA38-one-elementat1", CallsA38(() => one.Chunk(3).Select(c => SA38(c)).ElementAt(1)));
        Value("bA38-one-elementat-past", CallsA38(() => one.Chunk(3).Select(c => SA38(c)).ElementAt(9)));
        Value("bA38-one-elementat-neg", CallsA38(() => one.Chunk(3).Select(c => SA38(c)).ElementAt(-1)));
        Value("bA38-one-elementatordefault", CallsA38(() => one.Chunk(2).Select(c => SA38(c)).ElementAtOrDefault(2)));
        Value("bA38-one-todictionary", CallsA38(() => one.Chunk(3).Select(c => SA38(c)).ToDictionary(x => x).Count));
        Value("bA38-one-todictionary-kv", CallsA38(() => one.Chunk(2).Select(c => SA38(c)).ToDictionary(x => x, x => x + 1).Count));
        Value("bA38-one-todictionary-chunk-key", CallsA38(() => one.Chunk(2).ToDictionary(c => c.Length).Count));
        Value("bA38-one-select-select-last", CallsA38(() => one.Chunk(2).Select(c => SA38(c)).Select(x => x * 2).Last()));
        Value("bA38-one-last-pred", CallsA38(() => one.Chunk(2).Select(c => SA38(c)).Last(x => x > 4)));
        Value("bA38-one-count", CallsA38(() => one.Chunk(2).Select(c => SA38(c)).Count()));
        Value("bA38-one-first", CallsA38(() => one.Chunk(2).Select(c => SA38(c)).First()));
        Value("bA38-none-last", CallsA38(() => none.Chunk(3).Select(c => SA38(c)).Last()));
        Value("bA38-none-lastordefault", CallsA38(() => none.Chunk(3).Select(c => SA38(c)).LastOrDefault()));
        Value("bA38-none-elementat1", CallsA38(() => none.Chunk(3).Select(c => SA38(c)).ElementAt(1)));
        Value("bA38-none-elementat-past", CallsA38(() => none.Chunk(3).Select(c => SA38(c)).ElementAt(9)));
        Value("bA38-none-elementat-neg", CallsA38(() => none.Chunk(3).Select(c => SA38(c)).ElementAt(-1)));
        Value("bA38-none-elementatordefault", CallsA38(() => none.Chunk(2).Select(c => SA38(c)).ElementAtOrDefault(2)));
        Value("bA38-none-todictionary", CallsA38(() => none.Chunk(3).Select(c => SA38(c)).ToDictionary(x => x).Count));
        Value("bA38-none-todictionary-kv", CallsA38(() => none.Chunk(2).Select(c => SA38(c)).ToDictionary(x => x, x => x + 1).Count));
        Value("bA38-none-todictionary-chunk-key", CallsA38(() => none.Chunk(2).ToDictionary(c => c.Length).Count));
        Value("bA38-none-select-select-last", CallsA38(() => none.Chunk(2).Select(c => SA38(c)).Select(x => x * 2).Last()));
        Value("bA38-none-last-pred", CallsA38(() => none.Chunk(2).Select(c => SA38(c)).Last(x => x > 4)));
        Value("bA38-none-count", CallsA38(() => none.Chunk(2).Select(c => SA38(c)).Count()));
        Value("bA38-none-first", CallsA38(() => none.Chunk(2).Select(c => SA38(c)).First()));
        Value("bA38-list-last", CallsA38(() => list.Chunk(3).Select(c => SA38(c)).Last()));
        Value("bA38-list-lastordefault", CallsA38(() => list.Chunk(3).Select(c => SA38(c)).LastOrDefault()));
        Value("bA38-list-elementat1", CallsA38(() => list.Chunk(3).Select(c => SA38(c)).ElementAt(1)));
        Value("bA38-list-elementat-past", CallsA38(() => list.Chunk(3).Select(c => SA38(c)).ElementAt(9)));
        Value("bA38-list-elementat-neg", CallsA38(() => list.Chunk(3).Select(c => SA38(c)).ElementAt(-1)));
        Value("bA38-list-elementatordefault", CallsA38(() => list.Chunk(2).Select(c => SA38(c)).ElementAtOrDefault(2)));
        Value("bA38-list-todictionary", CallsA38(() => list.Chunk(3).Select(c => SA38(c)).ToDictionary(x => x).Count));
        Value("bA38-list-todictionary-kv", CallsA38(() => list.Chunk(2).Select(c => SA38(c)).ToDictionary(x => x, x => x + 1).Count));
        Value("bA38-list-todictionary-chunk-key", CallsA38(() => list.Chunk(2).ToDictionary(c => c.Length).Count));
        Value("bA38-list-select-select-last", CallsA38(() => list.Chunk(2).Select(c => SA38(c)).Select(x => x * 2).Last()));
        Value("bA38-list-last-pred", CallsA38(() => list.Chunk(2).Select(c => SA38(c)).Last(x => x > 4)));
        Value("bA38-list-count", CallsA38(() => list.Chunk(2).Select(c => SA38(c)).Count()));
        Value("bA38-list-first", CallsA38(() => list.Chunk(2).Select(c => SA38(c)).First()));
        Value("bA38-coll-last", CallsA38(() => coll.Chunk(3).Select(c => SA38(c)).Last()));
        Value("bA38-coll-lastordefault", CallsA38(() => coll.Chunk(3).Select(c => SA38(c)).LastOrDefault()));
        Value("bA38-coll-elementat1", CallsA38(() => coll.Chunk(3).Select(c => SA38(c)).ElementAt(1)));
        Value("bA38-coll-elementat-past", CallsA38(() => coll.Chunk(3).Select(c => SA38(c)).ElementAt(9)));
        Value("bA38-coll-elementat-neg", CallsA38(() => coll.Chunk(3).Select(c => SA38(c)).ElementAt(-1)));
        Value("bA38-coll-elementatordefault", CallsA38(() => coll.Chunk(2).Select(c => SA38(c)).ElementAtOrDefault(2)));
        Value("bA38-coll-todictionary", CallsA38(() => coll.Chunk(3).Select(c => SA38(c)).ToDictionary(x => x).Count));
        Value("bA38-coll-todictionary-kv", CallsA38(() => coll.Chunk(2).Select(c => SA38(c)).ToDictionary(x => x, x => x + 1).Count));
        Value("bA38-coll-todictionary-chunk-key", CallsA38(() => coll.Chunk(2).ToDictionary(c => c.Length).Count));
        Value("bA38-coll-select-select-last", CallsA38(() => coll.Chunk(2).Select(c => SA38(c)).Select(x => x * 2).Last()));
        Value("bA38-coll-last-pred", CallsA38(() => coll.Chunk(2).Select(c => SA38(c)).Last(x => x > 4)));
        Value("bA38-coll-count", CallsA38(() => coll.Chunk(2).Select(c => SA38(c)).Count()));
        Value("bA38-coll-first", CallsA38(() => coll.Chunk(2).Select(c => SA38(c)).First()));
        Value("bA38-tlist-last", CallsA38(() => tlist.Chunk(3).Select(c => SA38(c)).Last()));
        Value("bA38-tlist-lastordefault", CallsA38(() => tlist.Chunk(3).Select(c => SA38(c)).LastOrDefault()));
        Value("bA38-tlist-elementat1", CallsA38(() => tlist.Chunk(3).Select(c => SA38(c)).ElementAt(1)));
        Value("bA38-tlist-elementat-past", CallsA38(() => tlist.Chunk(3).Select(c => SA38(c)).ElementAt(9)));
        Value("bA38-tlist-elementat-neg", CallsA38(() => tlist.Chunk(3).Select(c => SA38(c)).ElementAt(-1)));
        Value("bA38-tlist-elementatordefault", CallsA38(() => tlist.Chunk(2).Select(c => SA38(c)).ElementAtOrDefault(2)));
        Value("bA38-tlist-todictionary", CallsA38(() => tlist.Chunk(3).Select(c => SA38(c)).ToDictionary(x => x).Count));
        Value("bA38-tlist-todictionary-kv", CallsA38(() => tlist.Chunk(2).Select(c => SA38(c)).ToDictionary(x => x, x => x + 1).Count));
        Value("bA38-tlist-todictionary-chunk-key", CallsA38(() => tlist.Chunk(2).ToDictionary(c => c.Length).Count));
        Value("bA38-tlist-select-select-last", CallsA38(() => tlist.Chunk(2).Select(c => SA38(c)).Select(x => x * 2).Last()));
        Value("bA38-tlist-last-pred", CallsA38(() => tlist.Chunk(2).Select(c => SA38(c)).Last(x => x > 4)));
        Value("bA38-tlist-count", CallsA38(() => tlist.Chunk(2).Select(c => SA38(c)).Count()));
        Value("bA38-tlist-first", CallsA38(() => tlist.Chunk(2).Select(c => SA38(c)).First()));
        Value("bA38-zip-last", CallsA38(() => a.Zip(one).Select(t => SA38(new[] { t.First, t.Second })).Last()));
        Value("bA38-zip-elementat", CallsA38(() => a.Zip(a).Select(t => SA38(new[] { t.First, t.Second })).ElementAt(2)));
        Value("bA38-zip-elementat-past", CallsA38(() => a.Zip(one).Select(t => SA38(new[] { t.First, t.Second })).ElementAt(2)));
        Value("bA38-zip-todictionary", CallsA38(() => a.Zip(a).Select(t => SA38(new[] { t.First })).ToDictionary(x => x).Count));
        Value("bA38-zip-lastordefault-empty", CallsA38(() => none.Zip(a).Select(t => SA38(new[] { t.First })).LastOrDefault()));
        Value("bA38-chunk-where-select-last", CallsA38(() => a.Chunk(2).Where(c => c.Length > 1).Select(c => SA38(c)).Last()));
    }
}
