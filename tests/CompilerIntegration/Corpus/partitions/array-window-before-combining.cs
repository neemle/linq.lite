#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 30: a Skip or Take window of an array in front of Concat, Union, Append, Prepend, DefaultIfEmpty or Chunk. The BCL builds a partition iterator over the array, so the stage sees the elements of the window; a Take that has
// taken its count ends the source before it is asked again, a count of zero or less never reads it (the empty array, which Concat answers with the other operand), and everything after the stage works on the merged sequence.
// The logged calls of the lambdas after the stage are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA30(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : "Exception") + "|" + TakeLog(); }
    }
    static string Join30<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));
    static bool WA30(int x) { FamilyLog.Log.Add("w" + x); return x > 1; }
    static int SA30(int x) { FamilyLog.Log.Add("s" + x); return x * 2; }

    [CorpusEntry] static void BatchA30()
    {
        int[] a = { 3, 1, 2, 4, 5 };
        int[] b = { 2, 4, 9 };
        int[] none = Array.Empty<int>();
        Value("bA30-take-concat-toarray", CallsA30(() => Join30(a.Take(2).Concat(b).ToArray())));
        Value("bA30-skip-concat-toarray", CallsA30(() => Join30(a.Skip(3).Concat(b).ToArray())));
        Value("bA30-skip-take-concat-toarray", CallsA30(() => Join30(a.Skip(1).Take(2).Concat(b).ToArray())));
        Value("bA30-take0-concat-toarray", CallsA30(() => Join30(a.Take(0).Concat(b).ToArray())));
        Value("bA30-takenegative-concat-toarray", CallsA30(() => Join30(a.Take(-4).Concat(b).ToArray())));
        Value("bA30-skipnegative-concat-toarray", CallsA30(() => Join30(a.Skip(-4).Concat(b).ToArray())));
        Value("bA30-skip-all-concat-toarray", CallsA30(() => Join30(a.Skip(9).Concat(b).ToArray())));
        Value("bA30-take-more-concat-toarray", CallsA30(() => Join30(a.Take(9).Concat(b).ToArray())));
        Value("bA30-take-concat-empty-second", CallsA30(() => Join30(a.Take(2).Concat(none).ToArray())));
        Value("bA30-take-concat-count", CallsA30(() => a.Take(2).Concat(b).Count()));
        Value("bA30-take-concat-first", CallsA30(() => a.Skip(1).Take(2).Concat(b).First()));
        Value("bA30-take0-concat-first", CallsA30(() => a.Take(0).Concat(b).First()));
        Value("bA30-take-concat-last", CallsA30(() => a.Take(2).Concat(b).Last()));
        Value("bA30-take-concat-elementat", CallsA30(() => a.Take(2).Concat(b).ElementAt(3)));
        Value("bA30-take-concat-any", CallsA30(() => a.Take(0).Concat(none).Any()));
        Value("bA30-take-concat-sum", CallsA30(() => a.Take(3).Concat(b).Sum()));
        Value("bA30-take-concat-contains", CallsA30(() => a.Take(3).Concat(b).Contains(9)));
        Value("bA30-take-concat-where", CallsA30(() => Join30(a.Take(3).Concat(b).Where(x => WA30(x)).ToArray())));
        Value("bA30-take-concat-where-first", CallsA30(() => a.Skip(1).Concat(b).Where(x => WA30(x)).First()));
        Value("bA30-take-concat-select-count", CallsA30(() => a.Take(2).Concat(b).Select(x => SA30(x)).Count()));
        Value("bA30-take-concat-take", CallsA30(() => Join30(a.Take(2).Concat(b).Take(3).ToArray())));
        Value("bA30-skip-concat-skip", CallsA30(() => Join30(a.Skip(2).Concat(b).Skip(2).ToArray())));
        Value("bA30-take-append", CallsA30(() => Join30(a.Take(2).Append(7).ToArray())));
        Value("bA30-skip-prepend", CallsA30(() => Join30(a.Skip(3).Prepend(7).ToArray())));
        Value("bA30-take-append-where-last", CallsA30(() => a.Take(3).Append(7).Where(x => WA30(x)).Last()));
        Value("bA30-skip-all-append-toarray", CallsA30(() => Join30(a.Skip(9).Append(7).ToArray())));
        Value("bA30-skip-all-prepend-toarray", CallsA30(() => Join30(a.Skip(9).Prepend(7).ToArray())));
        Value("bA30-skip-all-append-tolist", CallsA30(() => Join30(a.Skip(9).Append(7).ToList())));
        Value("bA30-skip-all-concat-tolist", CallsA30(() => Join30(a.Skip(9).Concat(b).ToList())));
        Value("bA30-skip-exact-concat-toarray", CallsA30(() => Join30(a.Skip(5).Concat(b).ToArray())));
        Value("bA30-skip-all-concat-sum", CallsA30(() => a.Skip(9).Concat(b).Sum()));
        Value("bA30-skip-all-concat-count", CallsA30(() => a.Skip(9).Concat(b).Count()));
        Value("bA30-skip-all-concat-first", CallsA30(() => a.Skip(9).Concat(b).First()));
        Value("bA30-skip-all-concat-last", CallsA30(() => a.Skip(9).Concat(b).Last()));
        Value("bA30-skip-all-concat-contains", CallsA30(() => a.Skip(9).Concat(b).Contains(4)));
        Value("bA30-skip-all-concat-elementat", CallsA30(() => a.Skip(9).Concat(b).ElementAt(1)));
        Value("bA30-skip-all-union-toarray", CallsA30(() => Join30(a.Skip(9).Union(b).ToArray())));
        Value("bA30-skip-all-defaultifempty-toarray", CallsA30(() => Join30(a.Skip(9).DefaultIfEmpty(1).ToArray())));
        Value("bA30-skip-all-chunk-toarray", CallsA30(() => Join30(a.Skip(9).Chunk(2).Select(c => c.Length).ToArray())));
        Value("bA30-skip-all-take-append-toarray", CallsA30(() => Join30(a.Skip(9).Take(2).Append(7).ToArray())));
        Value("bA30-take-skip-all-concat-toarray", CallsA30(() => Join30(a.Take(2).Skip(5).Concat(b).ToArray())));
        Value("bA30-skip-skip-all-concat-toarray", CallsA30(() => Join30(a.Skip(2).Skip(9).Concat(b).ToArray())));
        Value("bA30-skip-take-all-prepend-toarray", CallsA30(() => Join30(a.Skip(7).Take(0).Prepend(7).ToArray())));
        Value("bA30-skip-two-appends-toarray", CallsA30(() => Join30(a.Skip(6).Append(7).Append(8).ToArray())));
        Value("bA30-skip-concat-concat-toarray", CallsA30(() => Join30(a.Skip(6).Concat(b).Concat(b).ToArray())));
        Value("bA30-skip-length-append-toarray", CallsA30(() => Join30(a.Skip(5).Append(7).ToArray())));
        Value("bA30-skip-append-where-toarray", CallsA30(() => Join30(a.Skip(9).Append(7).Where(x => WA30(x)).ToArray())));
        Value("bA30-take-defaultifempty", CallsA30(() => Join30(a.Skip(9).DefaultIfEmpty(-1).ToArray())));
        Value("bA30-take-defaultifempty-nonempty", CallsA30(() => Join30(a.Take(2).DefaultIfEmpty(-1).Where(x => WA30(x)).ToArray())));
        Value("bA30-take-chunk", CallsA30(() => Join30(a.Take(4).Chunk(3).Select(c => c.Length).ToArray())));
        Value("bA30-skip-chunk-count", CallsA30(() => a.Skip(1).Chunk(2).Count()));
        Value("bA30-take-union", CallsA30(() => Join30(a.Take(3).Union(b).ToArray())));
        Value("bA30-take-union-where", CallsA30(() => Join30(a.Take(3).Union(b).Where(x => WA30(x)).ToList())));
        Value("bA30-where-concat-toarray", CallsA30(() => Join30(a.Where(x => WA30(x)).Concat(b).ToArray())));
        Value("bA30-select-union-toarray", CallsA30(() => Join30(a.Select(x => SA30(x)).Union(b).ToArray())));
        Value("bA30-null-second", CallsA30(() => Join30(a.Take(2).Concat((int[])null!).ToArray())));
    }
}
