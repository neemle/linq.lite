#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 36: a Skip or Take window of a List<T> in front of Concat, Union, Append, Prepend, DefaultIfEmpty or Chunk. The BCL builds a partition iterator over the array, so the stage sees the elements of the window; a Take that has
// taken its count ends the source before it is asked again, a count of zero or less never reads it (the empty array, which Concat answers with the other operand), and everything after the stage works on the merged sequence.
// The logged calls of the lambdas after the stage are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA36(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : "Exception") + "|" + TakeLog(); }
    }
    static string Cap36(List<int> l) => Join36(l) + "#" + l.Capacity;
    static string Join36<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));
    static bool WA36(int x) { FamilyLog.Log.Add("w" + x); return x > 1; }
    static int SA36(int x) { FamilyLog.Log.Add("s" + x); return x * 2; }

    [CorpusEntry] static void BatchA36()
    {
        List<int> a = new() { 3, 1, 2, 4, 5 };
        int[] b = { 2, 4, 9 };
        int[] none = Array.Empty<int>();
        Value("bA36-take-concat-toarray", CallsA36(() => Join36(a.Take(2).Concat(b).ToArray())));
        Value("bA36-skip-concat-toarray", CallsA36(() => Join36(a.Skip(3).Concat(b).ToArray())));
        Value("bA36-skip-take-concat-toarray", CallsA36(() => Join36(a.Skip(1).Take(2).Concat(b).ToArray())));
        Value("bA36-take0-concat-toarray", CallsA36(() => Join36(a.Take(0).Concat(b).ToArray())));
        Value("bA36-takenegative-concat-toarray", CallsA36(() => Join36(a.Take(-4).Concat(b).ToArray())));
        Value("bA36-skipnegative-concat-toarray", CallsA36(() => Join36(a.Skip(-4).Concat(b).ToArray())));
        Value("bA36-skip-all-concat-toarray", CallsA36(() => Join36(a.Skip(9).Concat(b).ToArray())));
        Value("bA36-take-more-concat-toarray", CallsA36(() => Join36(a.Take(9).Concat(b).ToArray())));
        Value("bA36-take-concat-empty-second", CallsA36(() => Join36(a.Take(2).Concat(none).ToArray())));
        Value("bA36-take-concat-count", CallsA36(() => a.Take(2).Concat(b).Count()));
        Value("bA36-take-concat-first", CallsA36(() => a.Skip(1).Take(2).Concat(b).First()));
        Value("bA36-take0-concat-first", CallsA36(() => a.Take(0).Concat(b).First()));
        Value("bA36-take-concat-last", CallsA36(() => a.Take(2).Concat(b).Last()));
        Value("bA36-take-concat-elementat", CallsA36(() => a.Take(2).Concat(b).ElementAt(3)));
        Value("bA36-take-concat-any", CallsA36(() => a.Take(0).Concat(none).Any()));
        Value("bA36-take-concat-sum", CallsA36(() => a.Take(3).Concat(b).Sum()));
        Value("bA36-take-concat-contains", CallsA36(() => a.Take(3).Concat(b).Contains(9)));
        Value("bA36-take-concat-where", CallsA36(() => Join36(a.Take(3).Concat(b).Where(x => WA36(x)).ToArray())));
        Value("bA36-take-concat-where-first", CallsA36(() => a.Skip(1).Concat(b).Where(x => WA36(x)).First()));
        Value("bA36-take-concat-select-count", CallsA36(() => a.Take(2).Concat(b).Select(x => SA36(x)).Count()));
        Value("bA36-take-concat-take", CallsA36(() => Join36(a.Take(2).Concat(b).Take(3).ToArray())));
        Value("bA36-skip-concat-skip", CallsA36(() => Join36(a.Skip(2).Concat(b).Skip(2).ToArray())));
        Value("bA36-take-append", CallsA36(() => Join36(a.Take(2).Append(7).ToArray())));
        Value("bA36-skip-prepend", CallsA36(() => Join36(a.Skip(3).Prepend(7).ToArray())));
        Value("bA36-take-append-where-last", CallsA36(() => a.Take(3).Append(7).Where(x => WA36(x)).Last()));
        Value("bA36-skip-all-append-toarray", CallsA36(() => Join36(a.Skip(9).Append(7).ToArray())));
        Value("bA36-skip-all-prepend-toarray", CallsA36(() => Join36(a.Skip(9).Prepend(7).ToArray())));
        Value("bA36-skip-all-append-tolist", CallsA36(() => Join36(a.Skip(9).Append(7).ToList())));
        Value("bA36-skip-all-concat-tolist", CallsA36(() => Join36(a.Skip(9).Concat(b).ToList())));
        Value("bA36-skip-exact-concat-toarray", CallsA36(() => Join36(a.Skip(5).Concat(b).ToArray())));
        Value("bA36-skip-all-concat-sum", CallsA36(() => a.Skip(9).Concat(b).Sum()));
        Value("bA36-skip-all-concat-count", CallsA36(() => a.Skip(9).Concat(b).Count()));
        Value("bA36-skip-all-concat-first", CallsA36(() => a.Skip(9).Concat(b).First()));
        Value("bA36-skip-all-concat-last", CallsA36(() => a.Skip(9).Concat(b).Last()));
        Value("bA36-skip-all-concat-contains", CallsA36(() => a.Skip(9).Concat(b).Contains(4)));
        Value("bA36-skip-all-concat-elementat", CallsA36(() => a.Skip(9).Concat(b).ElementAt(1)));
        Value("bA36-skip-all-union-toarray", CallsA36(() => Join36(a.Skip(9).Union(b).ToArray())));
        Value("bA36-skip-all-defaultifempty-toarray", CallsA36(() => Join36(a.Skip(9).DefaultIfEmpty(1).ToArray())));
        Value("bA36-skip-all-chunk-toarray", CallsA36(() => Join36(a.Skip(9).Chunk(2).Select(c => c.Length).ToArray())));
        Value("bA36-skip-all-take-append-toarray", CallsA36(() => Join36(a.Skip(9).Take(2).Append(7).ToArray())));
        Value("bA36-take-skip-all-concat-toarray", CallsA36(() => Join36(a.Take(2).Skip(5).Concat(b).ToArray())));
        Value("bA36-skip-skip-all-concat-toarray", CallsA36(() => Join36(a.Skip(2).Skip(9).Concat(b).ToArray())));
        Value("bA36-skip-take-all-prepend-toarray", CallsA36(() => Join36(a.Skip(7).Take(0).Prepend(7).ToArray())));
        Value("bA36-skip-two-appends-toarray", CallsA36(() => Join36(a.Skip(6).Append(7).Append(8).ToArray())));
        Value("bA36-skip-concat-concat-toarray", CallsA36(() => Join36(a.Skip(6).Concat(b).Concat(b).ToArray())));
        Value("bA36-skip-length-append-toarray", CallsA36(() => Join36(a.Skip(5).Append(7).ToArray())));
        Value("bA36-skip-append-where-toarray", CallsA36(() => Join36(a.Skip(9).Append(7).Where(x => WA36(x)).ToArray())));
        Value("bA36-take-defaultifempty", CallsA36(() => Join36(a.Skip(9).DefaultIfEmpty(-1).ToArray())));
        Value("bA36-take-defaultifempty-nonempty", CallsA36(() => Join36(a.Take(2).DefaultIfEmpty(-1).Where(x => WA36(x)).ToArray())));
        Value("bA36-take-chunk", CallsA36(() => Join36(a.Take(4).Chunk(3).Select(c => c.Length).ToArray())));
        Value("bA36-skip-chunk-count", CallsA36(() => a.Skip(1).Chunk(2).Count()));
        Value("bA36-take-union", CallsA36(() => Join36(a.Take(3).Union(b).ToArray())));
        Value("bA36-take-union-where", CallsA36(() => Join36(a.Take(3).Union(b).Where(x => WA36(x)).ToList())));
        Value("bA36-where-concat-toarray", CallsA36(() => Join36(a.Where(x => WA36(x)).Concat(b).ToArray())));
        Value("bA36-select-union-toarray", CallsA36(() => Join36(a.Select(x => SA36(x)).Union(b).ToArray())));
        int[] arr = { 3, 1, 2, 4, 5 };
        List<int> lb = new() { 2, 4, 9 };
        List<int> lnone = new();
        Value("bA36-list-take-concat-list", CallsA36(() => Join36(a.Take(2).Concat(lb).ToArray())));
        Value("bA36-list-skip-concat-list-tolist", CallsA36(() => { var l = a.Skip(1).Concat(lb).ToList(); return Join36(l) + "#" + l.Capacity; }));
        Value("bA36-list-skip-concat-tolist-cap", CallsA36(() => { var l = a.Skip(1).Take(2).Concat(b).ToList(); return Join36(l) + "#" + l.Capacity; }));
        Value("bA36-list-skip-all-concat-tolist-cap", CallsA36(() => { var l = a.Skip(9).Concat(b).ToList(); return Join36(l) + "#" + l.Capacity; }));
        Value("bA36-list-skip-all-concat-empty-list", CallsA36(() => Join36(a.Skip(9).Concat(lnone).ToArray())));
        Value("bA36-list-take-concat-count-list", CallsA36(() => a.Take(2).Concat(lb).Count()));
        Value("bA36-list-take-concat-todictionary", CallsA36(() => a.Take(2).Concat(b).ToDictionary(x => x).Count));
        Value("bA36-list-skip-concat-hashset", CallsA36(() => a.Skip(2).Concat(b).ToHashSet().Count));
        Value("bA36-list-skip-concat-reverse", CallsA36(() => Join36(a.Skip(2).Concat(b).Reverse().ToArray())));
        Value("bA36-list-empty-take-concat", CallsA36(() => Join36(new List<int>().Take(2).Concat(b).ToArray())));
        Value("bA36-list-take-select-concat", CallsA36(() => Join36(a.Take(2).Select(x => SA36(x)).Concat(b).ToArray())));
        Value("bA36-list-skip-select-concat-count", CallsA36(() => a.Skip(1).Select(x => SA36(x)).Concat(b).Count()));
        Value("bA36-list-skip-select-append", CallsA36(() => Join36(a.Skip(1).Select(x => SA36(x)).Append(9).ToArray())));
        Value("bA36-list-skip-where-concat", CallsA36(() => Join36(a.Skip(1).Where(x => WA36(x)).Concat(b).ToArray())));
        Value("bA36-list-dict-take-append", CallsA36(() => a.Take(3).Append(7).ToDictionary(x => x, x => x * 2).Count));
        Value("bA36-list-dict-skip-prepend", CallsA36(() => a.Skip(2).Prepend(7).ToDictionary(x => x).Count));
        Value("bA36-list-dict-skip-all-prepend", CallsA36(() => a.Skip(9).Prepend(7).ToDictionary(x => x).Count));
        Value("bA36-list-dict-skip-defaultifempty", CallsA36(() => a.Skip(9).DefaultIfEmpty(-1).ToDictionary(x => x).Count));
        Value("bA36-list-dict-take-defaultifempty", CallsA36(() => a.Take(2).DefaultIfEmpty(-1).ToDictionary(x => x).Count));
        Value("bA36-list-dict-take-concat", CallsA36(() => a.Take(2).Concat(b).ToDictionary(x => x).Count));
        Value("bA36-list-dict-take0-concat", CallsA36(() => a.Take(0).Concat(b).ToDictionary(x => x).Count));
        Value("bA36-list-dict-skip-all-concat-none", CallsA36(() => a.Skip(9).Concat(none).ToDictionary(x => x).Count));
        Value("bA36-list-dict-duplicate", CallsA36(() => a.Skip(1).Concat(b).ToDictionary(x => x).Count));
        Value("bA36-list-last-take-concat-none", CallsA36(() => a.Take(2).Concat(none).Last()));
        Value("bA36-list-last-take0-concat-none", CallsA36(() => a.Take(0).Concat(none).LastOrDefault()));
        Value("bA36-list-last-skip-all-concat-none", CallsA36(() => a.Skip(9).Concat(none).LastOrDefault(-5)));
        Value("bA36-list-last-skip-all-concat-none-throws", CallsA36(() => a.Skip(9).Concat(none).Last()));
        Value("bA36-list-last-skip-take-concat", CallsA36(() => a.Skip(1).Take(2).Concat(b).Last()));
        Value("bA36-list-elementat-in-window", CallsA36(() => a.Skip(1).Take(2).Concat(b).ElementAt(1)));
        Value("bA36-list-elementat-in-second", CallsA36(() => a.Skip(1).Take(2).Concat(b).ElementAt(3)));
        Value("bA36-list-elementat-negative", CallsA36(() => a.Take(2).Concat(b).ElementAt(-1)));
        Value("bA36-list-elementat-past", CallsA36(() => a.Take(2).Concat(b).ElementAt(20)));
        Value("bA36-list-elementatordefault-past", CallsA36(() => a.Take(2).Concat(b).ElementAtOrDefault(20)));
        Value("bA36-list-elementat-take0", CallsA36(() => a.Take(0).Concat(b).ElementAt(1)));
        Value("bA36-list-contains-window-hit", CallsA36(() => a.Skip(1).Take(2).Concat(b).Contains(1)));
        Value("bA36-list-contains-window-miss", CallsA36(() => a.Skip(1).Take(2).Concat(b).Contains(3)));
        Value("bA36-list-contains-second", CallsA36(() => a.Skip(1).Take(2).Concat(b).Contains(9)));
        Value("bA36-list-contains-none", CallsA36(() => a.Skip(1).Take(2).Concat(b).Contains(77)));
        Value("bA36-list-concat-tolist-window-cap", CallsA36(() => Cap36(a.Skip(1).Take(2).Concat(lb).ToList())));
        Value("bA36-list-concat-tolist-take0-cap", CallsA36(() => Cap36(a.Take(0).Concat(lb).ToList())));
        Value("bA36-list-concat-tolist-skip-all-cap", CallsA36(() => Cap36(a.Skip(9).Concat(lb).ToList())));
        Value("bA36-array-dict-take-append", CallsA36(() => arr.Take(3).Append(7).ToDictionary(x => x, x => x * 2).Count));
        Value("bA36-array-dict-skip-prepend", CallsA36(() => arr.Skip(2).Prepend(7).ToDictionary(x => x).Count));
        Value("bA36-array-dict-skip-all-prepend", CallsA36(() => arr.Skip(9).Prepend(7).ToDictionary(x => x).Count));
        Value("bA36-array-dict-skip-defaultifempty", CallsA36(() => arr.Skip(9).DefaultIfEmpty(-1).ToDictionary(x => x).Count));
        Value("bA36-array-dict-take-defaultifempty", CallsA36(() => arr.Take(2).DefaultIfEmpty(-1).ToDictionary(x => x).Count));
        Value("bA36-array-dict-take-concat", CallsA36(() => arr.Take(2).Concat(b).ToDictionary(x => x).Count));
        Value("bA36-array-dict-take0-concat", CallsA36(() => arr.Take(0).Concat(b).ToDictionary(x => x).Count));
        Value("bA36-array-dict-skip-all-concat-none", CallsA36(() => arr.Skip(9).Concat(none).ToDictionary(x => x).Count));
        Value("bA36-array-dict-duplicate", CallsA36(() => arr.Skip(1).Concat(b).ToDictionary(x => x).Count));
        Value("bA36-array-last-take-concat-none", CallsA36(() => arr.Take(2).Concat(none).Last()));
        Value("bA36-array-last-take0-concat-none", CallsA36(() => arr.Take(0).Concat(none).LastOrDefault()));
        Value("bA36-array-last-skip-all-concat-none", CallsA36(() => arr.Skip(9).Concat(none).LastOrDefault(-5)));
        Value("bA36-array-last-skip-all-concat-none-throws", CallsA36(() => arr.Skip(9).Concat(none).Last()));
        Value("bA36-array-last-skip-take-concat", CallsA36(() => arr.Skip(1).Take(2).Concat(b).Last()));
        Value("bA36-array-elementat-in-window", CallsA36(() => arr.Skip(1).Take(2).Concat(b).ElementAt(1)));
        Value("bA36-array-elementat-in-second", CallsA36(() => arr.Skip(1).Take(2).Concat(b).ElementAt(3)));
        Value("bA36-array-elementat-negative", CallsA36(() => arr.Take(2).Concat(b).ElementAt(-1)));
        Value("bA36-array-elementat-past", CallsA36(() => arr.Take(2).Concat(b).ElementAt(20)));
        Value("bA36-array-elementatordefault-past", CallsA36(() => arr.Take(2).Concat(b).ElementAtOrDefault(20)));
        Value("bA36-array-elementat-take0", CallsA36(() => arr.Take(0).Concat(b).ElementAt(1)));
        Value("bA36-array-contains-window-hit", CallsA36(() => arr.Skip(1).Take(2).Concat(b).Contains(1)));
        Value("bA36-array-contains-window-miss", CallsA36(() => arr.Skip(1).Take(2).Concat(b).Contains(3)));
        Value("bA36-array-contains-second", CallsA36(() => arr.Skip(1).Take(2).Concat(b).Contains(9)));
        Value("bA36-array-contains-none", CallsA36(() => arr.Skip(1).Take(2).Concat(b).Contains(77)));
        Value("bA36-array-concat-tolist-window-cap", CallsA36(() => Cap36(arr.Skip(1).Take(2).Concat(lb).ToList())));
        Value("bA36-array-concat-tolist-take0-cap", CallsA36(() => Cap36(arr.Take(0).Concat(lb).ToList())));
        Value("bA36-array-concat-tolist-skip-all-cap", CallsA36(() => Cap36(arr.Skip(9).Concat(lb).ToList())));
        Value("bA36-null-second", CallsA36(() => Join36(a.Take(2).Concat((int[])null!).ToArray())));
    }
}
