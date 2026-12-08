#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 39: a Skip or Take window of an array or a List<T>, then Select calls, then Concat, Append or Prepend (the IList skip-take Select iterator in front of the stage). The selectors run on the elements of the window
// only, in order, and the stage's count and copy do not run them. The calls of the selectors are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA39(Func<object?> action)
    {
        FamilyLog.Log.Clear();
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + string.Join(",", FamilyLog.Log); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentException ? "ArgumentException" : "Exception") + "|" + string.Join(",", FamilyLog.Log); }
    }
    static string Join39<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));
    static string Cap39(List<int> l) => Join39(l) + "#" + l.Capacity;
    static int SA39(int x) { FamilyLog.Log.Add("s" + x); return x * 2; }

    [CorpusEntry] static void BatchA39()
    {
        int[] arr = { 3, 1, 2, 4, 5 };
        List<int> lst = new() { 3, 1, 2, 4, 5 };
        List<int> empty = new();
        int[] two = { 6, 7 };
        List<int> twoList = new() { 6, 7 };
        int[] noneArr = Array.Empty<int>();
        Value("bA39-arr-skip-select-concat", CallsA39(() => Join39(arr.Skip(1).Select(x => SA39(x)).Concat(two).ToArray())));
        Value("bA39-arr-take-select-concat-list", CallsA39(() => Join39(arr.Take(2).Select(x => SA39(x)).Concat(twoList).ToArray())));
        Value("bA39-arr-skip-take-select-select-concat", CallsA39(() => Join39(arr.Skip(1).Take(3).Select(x => SA39(x)).Select(x => x + 1).Concat(two).ToArray())));
        Value("bA39-arr-take0-select-concat", CallsA39(() => Join39(arr.Take(0).Select(x => SA39(x)).Concat(two).ToArray())));
        Value("bA39-arr-skip-all-select-concat", CallsA39(() => Join39(arr.Skip(9).Select(x => SA39(x)).Concat(two).ToArray())));
        Value("bA39-arr-skip-all-select-concat-empty", CallsA39(() => Join39(arr.Skip(9).Select(x => SA39(x)).Concat(noneArr).ToArray())));
        Value("bA39-arr-skip-select-concat-tolist-cap", CallsA39(() => Cap39(arr.Skip(1).Select(x => SA39(x)).Concat(two).ToList())));
        Value("bA39-arr-take-select-concat-tolist-cap", CallsA39(() => Cap39(arr.Take(3).Select(x => SA39(x)).Concat(twoList).ToList())));
        Value("bA39-arr-take0-select-concat-tolist-cap", CallsA39(() => Cap39(arr.Take(0).Select(x => SA39(x)).Concat(twoList).ToList())));
        Value("bA39-arr-skip-all-select-concat-tolist-cap", CallsA39(() => Cap39(arr.Skip(9).Select(x => SA39(x)).Concat(twoList).ToList())));
        Value("bA39-arr-skip-select-append", CallsA39(() => Join39(arr.Skip(1).Select(x => SA39(x)).Append(9).ToArray())));
        Value("bA39-arr-take-select-prepend", CallsA39(() => Join39(arr.Take(2).Select(x => SA39(x)).Prepend(9).ToArray())));
        Value("bA39-arr-skip-select-append-tolist-cap", CallsA39(() => Cap39(arr.Skip(1).Select(x => SA39(x)).Append(9).ToList())));
        Value("bA39-arr-skip-all-select-append", CallsA39(() => Join39(arr.Skip(9).Select(x => SA39(x)).Append(9).ToArray())));
        Value("bA39-arr-skip-select-mixed-tolist-cap", CallsA39(() => Cap39(arr.Skip(1).Select(x => SA39(x)).Prepend(7).Append(9).ToList())));
        Value("bA39-arr-skip-select-mixed-toarray", CallsA39(() => Join39(arr.Skip(1).Select(x => SA39(x)).Prepend(7).Append(9).ToArray())));
        Value("bA39-arr-skip-select-concat-count", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).Count()));
        Value("bA39-arr-skip-select-concat-first", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).First()));
        Value("bA39-arr-skip-select-concat-last", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).Last()));
        Value("bA39-lst-skip-select-concat", CallsA39(() => Join39(lst.Skip(1).Select(x => SA39(x)).Concat(two).ToArray())));
        Value("bA39-lst-take-select-concat-list", CallsA39(() => Join39(lst.Take(2).Select(x => SA39(x)).Concat(twoList).ToArray())));
        Value("bA39-lst-skip-take-select-select-concat", CallsA39(() => Join39(lst.Skip(1).Take(3).Select(x => SA39(x)).Select(x => x + 1).Concat(two).ToArray())));
        Value("bA39-lst-take0-select-concat", CallsA39(() => Join39(lst.Take(0).Select(x => SA39(x)).Concat(two).ToArray())));
        Value("bA39-lst-skip-all-select-concat", CallsA39(() => Join39(lst.Skip(9).Select(x => SA39(x)).Concat(two).ToArray())));
        Value("bA39-lst-skip-all-select-concat-empty", CallsA39(() => Join39(lst.Skip(9).Select(x => SA39(x)).Concat(noneArr).ToArray())));
        Value("bA39-lst-skip-select-concat-tolist-cap", CallsA39(() => Cap39(lst.Skip(1).Select(x => SA39(x)).Concat(two).ToList())));
        Value("bA39-lst-take-select-concat-tolist-cap", CallsA39(() => Cap39(lst.Take(3).Select(x => SA39(x)).Concat(twoList).ToList())));
        Value("bA39-lst-take0-select-concat-tolist-cap", CallsA39(() => Cap39(lst.Take(0).Select(x => SA39(x)).Concat(twoList).ToList())));
        Value("bA39-lst-skip-all-select-concat-tolist-cap", CallsA39(() => Cap39(lst.Skip(9).Select(x => SA39(x)).Concat(twoList).ToList())));
        Value("bA39-lst-skip-select-append", CallsA39(() => Join39(lst.Skip(1).Select(x => SA39(x)).Append(9).ToArray())));
        Value("bA39-lst-take-select-prepend", CallsA39(() => Join39(lst.Take(2).Select(x => SA39(x)).Prepend(9).ToArray())));
        Value("bA39-lst-skip-select-append-tolist-cap", CallsA39(() => Cap39(lst.Skip(1).Select(x => SA39(x)).Append(9).ToList())));
        Value("bA39-lst-skip-all-select-append", CallsA39(() => Join39(lst.Skip(9).Select(x => SA39(x)).Append(9).ToArray())));
        Value("bA39-lst-skip-select-mixed-tolist-cap", CallsA39(() => Cap39(lst.Skip(1).Select(x => SA39(x)).Prepend(7).Append(9).ToList())));
        Value("bA39-lst-skip-select-mixed-toarray", CallsA39(() => Join39(lst.Skip(1).Select(x => SA39(x)).Prepend(7).Append(9).ToArray())));
        Value("bA39-lst-skip-select-concat-count", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).Count()));
        Value("bA39-lst-skip-select-concat-first", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).First()));
        Value("bA39-lst-skip-select-concat-last", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).Last()));
        Value("bA39-empty-skip-select-concat", CallsA39(() => Join39(empty.Skip(1).Select(x => SA39(x)).Concat(two).ToArray())));
        Value("bA39-empty-take-select-concat-list", CallsA39(() => Join39(empty.Take(2).Select(x => SA39(x)).Concat(twoList).ToArray())));
        Value("bA39-empty-skip-take-select-select-concat", CallsA39(() => Join39(empty.Skip(1).Take(3).Select(x => SA39(x)).Select(x => x + 1).Concat(two).ToArray())));
        Value("bA39-empty-take0-select-concat", CallsA39(() => Join39(empty.Take(0).Select(x => SA39(x)).Concat(two).ToArray())));
        Value("bA39-empty-skip-all-select-concat", CallsA39(() => Join39(empty.Skip(9).Select(x => SA39(x)).Concat(two).ToArray())));
        Value("bA39-empty-skip-all-select-concat-empty", CallsA39(() => Join39(empty.Skip(9).Select(x => SA39(x)).Concat(noneArr).ToArray())));
        Value("bA39-empty-skip-select-concat-tolist-cap", CallsA39(() => Cap39(empty.Skip(1).Select(x => SA39(x)).Concat(two).ToList())));
        Value("bA39-empty-take-select-concat-tolist-cap", CallsA39(() => Cap39(empty.Take(3).Select(x => SA39(x)).Concat(twoList).ToList())));
        Value("bA39-empty-take0-select-concat-tolist-cap", CallsA39(() => Cap39(empty.Take(0).Select(x => SA39(x)).Concat(twoList).ToList())));
        Value("bA39-empty-skip-all-select-concat-tolist-cap", CallsA39(() => Cap39(empty.Skip(9).Select(x => SA39(x)).Concat(twoList).ToList())));
        Value("bA39-empty-skip-select-append", CallsA39(() => Join39(empty.Skip(1).Select(x => SA39(x)).Append(9).ToArray())));
        Value("bA39-empty-take-select-prepend", CallsA39(() => Join39(empty.Take(2).Select(x => SA39(x)).Prepend(9).ToArray())));
        Value("bA39-empty-skip-select-append-tolist-cap", CallsA39(() => Cap39(empty.Skip(1).Select(x => SA39(x)).Append(9).ToList())));
        Value("bA39-empty-skip-all-select-append", CallsA39(() => Join39(empty.Skip(9).Select(x => SA39(x)).Append(9).ToArray())));
        Value("bA39-empty-skip-select-mixed-tolist-cap", CallsA39(() => Cap39(empty.Skip(1).Select(x => SA39(x)).Prepend(7).Append(9).ToList())));
        Value("bA39-empty-skip-select-mixed-toarray", CallsA39(() => Join39(empty.Skip(1).Select(x => SA39(x)).Prepend(7).Append(9).ToArray())));
        Value("bA39-empty-skip-select-concat-count", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).Count()));
        Value("bA39-empty-skip-select-concat-first", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).First()));
        Value("bA39-empty-skip-select-concat-last", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).Last()));
        Value("bA39-arr-skip-select-concat-elementat0", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(0)));
        Value("bA39-arr-skip-select-concat-elementat2", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(2)));
        Value("bA39-arr-skip-select-concat-elementat-second", CallsA39(() => arr.Skip(3).Select(x => SA39(x)).Concat(two).ElementAt(2)));
        Value("bA39-arr-skip-select-concat-elementat-past", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(20)));
        Value("bA39-arr-skip-select-concat-elementat-neg", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(-1)));
        Value("bA39-arr-skip-select-concat-elementatordefault", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).ElementAtOrDefault(20)));
        Value("bA39-arr-skip-select-concat-contains-hit", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).Contains(4)));
        Value("bA39-arr-skip-select-concat-contains-second", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).Contains(7)));
        Value("bA39-arr-skip-select-concat-contains-miss", CallsA39(() => arr.Skip(1).Select(x => SA39(x)).Concat(two).Contains(77)));
        Value("bA39-arr-take-select-concat-last-none", CallsA39(() => arr.Take(2).Select(x => SA39(x)).Concat(noneArr).LastOrDefault()));
        Value("bA39-arr-take0-select-concat-first", CallsA39(() => arr.Take(0).Select(x => SA39(x)).Concat(two).First()));
        Value("bA39-arr-skip-all-select-concat-first", CallsA39(() => arr.Skip(9).Select(x => SA39(x)).Concat(two).First()));
        Value("bA39-arr-skip-all-select-concat-count", CallsA39(() => arr.Skip(9).Select(x => SA39(x)).Concat(two).Count()));
        Value("bA39-arr-take-select-select-concat-count", CallsA39(() => arr.Take(3).Select(x => SA39(x)).Select(x => x + 1).Concat(twoList).Count()));
        Value("bA39-arr-skip-select-concat-firstordefault-empty", CallsA39(() => arr.Skip(9).Select(x => SA39(x)).Concat(noneArr).FirstOrDefault()));
        Value("bA39-lst-skip-select-concat-elementat0", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(0)));
        Value("bA39-lst-skip-select-concat-elementat2", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(2)));
        Value("bA39-lst-skip-select-concat-elementat-second", CallsA39(() => lst.Skip(3).Select(x => SA39(x)).Concat(two).ElementAt(2)));
        Value("bA39-lst-skip-select-concat-elementat-past", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(20)));
        Value("bA39-lst-skip-select-concat-elementat-neg", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(-1)));
        Value("bA39-lst-skip-select-concat-elementatordefault", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).ElementAtOrDefault(20)));
        Value("bA39-lst-skip-select-concat-contains-hit", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).Contains(4)));
        Value("bA39-lst-skip-select-concat-contains-second", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).Contains(7)));
        Value("bA39-lst-skip-select-concat-contains-miss", CallsA39(() => lst.Skip(1).Select(x => SA39(x)).Concat(two).Contains(77)));
        Value("bA39-lst-take-select-concat-last-none", CallsA39(() => lst.Take(2).Select(x => SA39(x)).Concat(noneArr).LastOrDefault()));
        Value("bA39-lst-take0-select-concat-first", CallsA39(() => lst.Take(0).Select(x => SA39(x)).Concat(two).First()));
        Value("bA39-lst-skip-all-select-concat-first", CallsA39(() => lst.Skip(9).Select(x => SA39(x)).Concat(two).First()));
        Value("bA39-lst-skip-all-select-concat-count", CallsA39(() => lst.Skip(9).Select(x => SA39(x)).Concat(two).Count()));
        Value("bA39-lst-take-select-select-concat-count", CallsA39(() => lst.Take(3).Select(x => SA39(x)).Select(x => x + 1).Concat(twoList).Count()));
        Value("bA39-lst-skip-select-concat-firstordefault-empty", CallsA39(() => lst.Skip(9).Select(x => SA39(x)).Concat(noneArr).FirstOrDefault()));
        Value("bA39-empty-skip-select-concat-elementat0", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(0)));
        Value("bA39-empty-skip-select-concat-elementat2", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(2)));
        Value("bA39-empty-skip-select-concat-elementat-second", CallsA39(() => empty.Skip(3).Select(x => SA39(x)).Concat(two).ElementAt(2)));
        Value("bA39-empty-skip-select-concat-elementat-past", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(20)));
        Value("bA39-empty-skip-select-concat-elementat-neg", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).ElementAt(-1)));
        Value("bA39-empty-skip-select-concat-elementatordefault", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).ElementAtOrDefault(20)));
        Value("bA39-empty-skip-select-concat-contains-hit", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).Contains(4)));
        Value("bA39-empty-skip-select-concat-contains-second", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).Contains(7)));
        Value("bA39-empty-skip-select-concat-contains-miss", CallsA39(() => empty.Skip(1).Select(x => SA39(x)).Concat(two).Contains(77)));
        Value("bA39-empty-take-select-concat-last-none", CallsA39(() => empty.Take(2).Select(x => SA39(x)).Concat(noneArr).LastOrDefault()));
        Value("bA39-empty-take0-select-concat-first", CallsA39(() => empty.Take(0).Select(x => SA39(x)).Concat(two).First()));
        Value("bA39-empty-skip-all-select-concat-first", CallsA39(() => empty.Skip(9).Select(x => SA39(x)).Concat(two).First()));
        Value("bA39-empty-skip-all-select-concat-count", CallsA39(() => empty.Skip(9).Select(x => SA39(x)).Concat(two).Count()));
        Value("bA39-empty-take-select-select-concat-count", CallsA39(() => empty.Take(3).Select(x => SA39(x)).Select(x => x + 1).Concat(twoList).Count()));
        Value("bA39-empty-skip-select-concat-firstordefault-empty", CallsA39(() => empty.Skip(9).Select(x => SA39(x)).Concat(noneArr).FirstOrDefault()));
    }
}
