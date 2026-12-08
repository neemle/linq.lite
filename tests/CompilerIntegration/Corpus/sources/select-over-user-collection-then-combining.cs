#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 37: Select over a user collection (an ICollection<T> that is no list, and an IList<T>), then Append, Prepend, DefaultIfEmpty or Concat. The BCL asks the collection for its count and copies
// from it (or enumerates it) depending on the Select iterator in front, so the logged accesses of the collection and the calls of the selector are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA37(Func<object?> action)
    {
        FamilyLog.Log.Clear();
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + string.Join(",", FamilyLog.Log); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentException ? "ArgumentException" : "Exception") + "|" + string.Join(",", FamilyLog.Log); }
    }
    static string Join37<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));
    static string Cap37(List<int> l) => Join37(l) + "#" + l.Capacity;
    static int SA37(int x) { FamilyLog.Log.Add("s" + x); return x + 1; }
    static bool WA37(int x) { FamilyLog.Log.Add("w" + x); return x > 2; }

    [CorpusEntry] static void BatchA37()
    {
        var coll = new TracedCollection<int>("c", 3, 1, 2, 4);
        Value("bA37-coll-append-toarray", CallsA37(() => Join37(coll.Select(x => SA37(x)).Append(9).ToArray())));
        Value("bA37-coll-prepend-toarray", CallsA37(() => Join37(coll.Select(x => SA37(x)).Prepend(9).ToArray())));
        Value("bA37-coll-append-tolist", CallsA37(() => Join37(coll.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-coll-append-append-toarray", CallsA37(() => Join37(coll.Select(x => SA37(x)).Append(9).Append(8).ToArray())));
        Value("bA37-coll-append-count", CallsA37(() => coll.Select(x => SA37(x)).Append(9).Count()));
        Value("bA37-coll-append-first", CallsA37(() => coll.Select(x => SA37(x)).Append(9).First()));
        Value("bA37-coll-append-last", CallsA37(() => coll.Select(x => SA37(x)).Append(9).Last()));
        Value("bA37-coll-append-elementat", CallsA37(() => coll.Select(x => SA37(x)).Append(9).ElementAt(2)));
        Value("bA37-coll-append-contains", CallsA37(() => coll.Select(x => SA37(x)).Append(9).Contains(5)));
        Value("bA37-coll-append-any", CallsA37(() => coll.Select(x => SA37(x)).Append(9).Any()));
        Value("bA37-coll-append-todictionary", CallsA37(() => coll.Select(x => SA37(x)).Append(9).ToDictionary(x => x).Count));
        Value("bA37-coll-append-where", CallsA37(() => Join37(coll.Select(x => SA37(x)).Append(9).Where(x => WA37(x)).ToArray())));
        Value("bA37-coll-defaultifempty-toarray", CallsA37(() => Join37(coll.Select(x => SA37(x)).DefaultIfEmpty(7).ToArray())));
        Value("bA37-coll-concat-toarray", CallsA37(() => Join37(coll.Select(x => SA37(x)).Concat(new[] { 6, 7 }).ToArray())));
        Value("bA37-coll-select-select-append", CallsA37(() => Join37(coll.Select(x => SA37(x)).Select(x => x * 2).Append(9).ToArray())));
        var list = new TracedList<int>("l", 3, 1, 2, 4);
        Value("bA37-list-append-toarray", CallsA37(() => Join37(list.Select(x => SA37(x)).Append(9).ToArray())));
        Value("bA37-list-prepend-toarray", CallsA37(() => Join37(list.Select(x => SA37(x)).Prepend(9).ToArray())));
        Value("bA37-list-append-tolist", CallsA37(() => Join37(list.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-list-append-append-toarray", CallsA37(() => Join37(list.Select(x => SA37(x)).Append(9).Append(8).ToArray())));
        Value("bA37-list-append-count", CallsA37(() => list.Select(x => SA37(x)).Append(9).Count()));
        Value("bA37-list-append-first", CallsA37(() => list.Select(x => SA37(x)).Append(9).First()));
        Value("bA37-list-append-last", CallsA37(() => list.Select(x => SA37(x)).Append(9).Last()));
        Value("bA37-list-append-elementat", CallsA37(() => list.Select(x => SA37(x)).Append(9).ElementAt(2)));
        Value("bA37-list-append-contains", CallsA37(() => list.Select(x => SA37(x)).Append(9).Contains(5)));
        Value("bA37-list-append-any", CallsA37(() => list.Select(x => SA37(x)).Append(9).Any()));
        Value("bA37-list-append-todictionary", CallsA37(() => list.Select(x => SA37(x)).Append(9).ToDictionary(x => x).Count));
        Value("bA37-list-append-where", CallsA37(() => Join37(list.Select(x => SA37(x)).Append(9).Where(x => WA37(x)).ToArray())));
        Value("bA37-list-defaultifempty-toarray", CallsA37(() => Join37(list.Select(x => SA37(x)).DefaultIfEmpty(7).ToArray())));
        Value("bA37-list-concat-toarray", CallsA37(() => Join37(list.Select(x => SA37(x)).Concat(new[] { 6, 7 }).ToArray())));
        Value("bA37-list-select-select-append", CallsA37(() => Join37(list.Select(x => SA37(x)).Select(x => x * 2).Append(9).ToArray())));
        var empty_coll = new TracedCollection<int>("c");
        Value("bA37-empty-coll-append-toarray", CallsA37(() => Join37(empty_coll.Select(x => SA37(x)).Append(9).ToArray())));
        Value("bA37-empty-coll-prepend-toarray", CallsA37(() => Join37(empty_coll.Select(x => SA37(x)).Prepend(9).ToArray())));
        Value("bA37-empty-coll-append-tolist", CallsA37(() => Join37(empty_coll.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-empty-coll-append-append-toarray", CallsA37(() => Join37(empty_coll.Select(x => SA37(x)).Append(9).Append(8).ToArray())));
        Value("bA37-empty-coll-append-count", CallsA37(() => empty_coll.Select(x => SA37(x)).Append(9).Count()));
        Value("bA37-empty-coll-append-first", CallsA37(() => empty_coll.Select(x => SA37(x)).Append(9).First()));
        Value("bA37-empty-coll-append-last", CallsA37(() => empty_coll.Select(x => SA37(x)).Append(9).Last()));
        Value("bA37-empty-coll-append-elementat", CallsA37(() => empty_coll.Select(x => SA37(x)).Append(9).ElementAt(2)));
        Value("bA37-empty-coll-append-contains", CallsA37(() => empty_coll.Select(x => SA37(x)).Append(9).Contains(5)));
        Value("bA37-empty-coll-append-any", CallsA37(() => empty_coll.Select(x => SA37(x)).Append(9).Any()));
        Value("bA37-empty-coll-append-todictionary", CallsA37(() => empty_coll.Select(x => SA37(x)).Append(9).ToDictionary(x => x).Count));
        Value("bA37-empty-coll-append-where", CallsA37(() => Join37(empty_coll.Select(x => SA37(x)).Append(9).Where(x => WA37(x)).ToArray())));
        Value("bA37-empty-coll-defaultifempty-toarray", CallsA37(() => Join37(empty_coll.Select(x => SA37(x)).DefaultIfEmpty(7).ToArray())));
        Value("bA37-empty-coll-concat-toarray", CallsA37(() => Join37(empty_coll.Select(x => SA37(x)).Concat(new[] { 6, 7 }).ToArray())));
        Value("bA37-empty-coll-select-select-append", CallsA37(() => Join37(empty_coll.Select(x => SA37(x)).Select(x => x * 2).Append(9).ToArray())));
        var empty_list = new TracedList<int>("l");
        Value("bA37-empty-list-append-toarray", CallsA37(() => Join37(empty_list.Select(x => SA37(x)).Append(9).ToArray())));
        Value("bA37-empty-list-prepend-toarray", CallsA37(() => Join37(empty_list.Select(x => SA37(x)).Prepend(9).ToArray())));
        Value("bA37-empty-list-append-tolist", CallsA37(() => Join37(empty_list.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-empty-list-append-append-toarray", CallsA37(() => Join37(empty_list.Select(x => SA37(x)).Append(9).Append(8).ToArray())));
        Value("bA37-empty-list-append-count", CallsA37(() => empty_list.Select(x => SA37(x)).Append(9).Count()));
        Value("bA37-empty-list-append-first", CallsA37(() => empty_list.Select(x => SA37(x)).Append(9).First()));
        Value("bA37-empty-list-append-last", CallsA37(() => empty_list.Select(x => SA37(x)).Append(9).Last()));
        Value("bA37-empty-list-append-elementat", CallsA37(() => empty_list.Select(x => SA37(x)).Append(9).ElementAt(2)));
        Value("bA37-empty-list-append-contains", CallsA37(() => empty_list.Select(x => SA37(x)).Append(9).Contains(5)));
        Value("bA37-empty-list-append-any", CallsA37(() => empty_list.Select(x => SA37(x)).Append(9).Any()));
        Value("bA37-empty-list-append-todictionary", CallsA37(() => empty_list.Select(x => SA37(x)).Append(9).ToDictionary(x => x).Count));
        Value("bA37-empty-list-append-where", CallsA37(() => Join37(empty_list.Select(x => SA37(x)).Append(9).Where(x => WA37(x)).ToArray())));
        Value("bA37-empty-list-defaultifempty-toarray", CallsA37(() => Join37(empty_list.Select(x => SA37(x)).DefaultIfEmpty(7).ToArray())));
        Value("bA37-empty-list-concat-toarray", CallsA37(() => Join37(empty_list.Select(x => SA37(x)).Concat(new[] { 6, 7 }).ToArray())));
        Value("bA37-empty-list-select-select-append", CallsA37(() => Join37(empty_list.Select(x => SA37(x)).Select(x => x * 2).Append(9).ToArray())));
        var plain = new List<int> { 3, 1, 2, 4 };
        var plainEmpty = new List<int>();
        Value("bA37-plain-append-toarray", CallsA37(() => Join37(plain.Select(x => SA37(x)).Append(9).ToArray())));
        Value("bA37-plain-prepend-tolist-cap", CallsA37(() => Cap37(plain.Select(x => SA37(x)).Prepend(9).ToList())));
        Value("bA37-plain-append-tolist-cap", CallsA37(() => Cap37(plain.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-plain-two-appends-tolist-cap", CallsA37(() => Cap37(plain.Select(x => SA37(x)).Append(9).Append(8).ToList())));
        Value("bA37-plain-mixed-tolist-cap", CallsA37(() => Cap37(plain.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToList())));
        Value("bA37-plain-mixed-toarray", CallsA37(() => Join37(plain.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToArray())));
        Value("bA37-plain-select-select-toarray", CallsA37(() => Join37(plain.Select(x => SA37(x)).Select(x => x * 2).Append(9).ToArray())));
        Value("bA37-plain-empty-append-toarray", CallsA37(() => Join37(plainEmpty.Select(x => SA37(x)).Append(9).ToArray())));
        Value("bA37-plain-empty-prepend-tolist-cap", CallsA37(() => Cap37(plainEmpty.Select(x => SA37(x)).Prepend(9).ToList())));
        Value("bA37-plain-empty-append-tolist-cap", CallsA37(() => Cap37(plainEmpty.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-plain-empty-two-appends-tolist-cap", CallsA37(() => Cap37(plainEmpty.Select(x => SA37(x)).Append(9).Append(8).ToList())));
        Value("bA37-plain-empty-mixed-tolist-cap", CallsA37(() => Cap37(plainEmpty.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToList())));
        Value("bA37-plain-empty-mixed-toarray", CallsA37(() => Join37(plainEmpty.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToArray())));
        Value("bA37-plain-empty-select-select-toarray", CallsA37(() => Join37(plainEmpty.Select(x => SA37(x)).Select(x => x * 2).Append(9).ToArray())));
        Value("bA37-coll-prepend-tolist-cap", CallsA37(() => Cap37(coll.Select(x => SA37(x)).Prepend(9).ToList())));
        Value("bA37-coll-append-tolist-cap", CallsA37(() => Cap37(coll.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-coll-mixed-tolist-cap", CallsA37(() => Cap37(coll.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToList())));
        Value("bA37-coll-mixed-toarray", CallsA37(() => Join37(coll.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToArray())));
        Value("bA37-coll-mixed-count", CallsA37(() => coll.Select(x => SA37(x)).Prepend(7).Append(9).Count()));
        Value("bA37-coll-select-select-count", CallsA37(() => coll.Select(x => SA37(x)).Select(x => x * 2).Append(9).Count()));
        Value("bA37-list-prepend-tolist-cap", CallsA37(() => Cap37(list.Select(x => SA37(x)).Prepend(9).ToList())));
        Value("bA37-list-append-tolist-cap", CallsA37(() => Cap37(list.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-list-mixed-tolist-cap", CallsA37(() => Cap37(list.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToList())));
        Value("bA37-list-mixed-toarray", CallsA37(() => Join37(list.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToArray())));
        Value("bA37-list-mixed-count", CallsA37(() => list.Select(x => SA37(x)).Prepend(7).Append(9).Count()));
        Value("bA37-list-select-select-count", CallsA37(() => list.Select(x => SA37(x)).Select(x => x * 2).Append(9).Count()));
        Value("bA37-empty_coll-prepend-tolist-cap", CallsA37(() => Cap37(empty_coll.Select(x => SA37(x)).Prepend(9).ToList())));
        Value("bA37-empty_coll-append-tolist-cap", CallsA37(() => Cap37(empty_coll.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-empty_coll-mixed-tolist-cap", CallsA37(() => Cap37(empty_coll.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToList())));
        Value("bA37-empty_coll-mixed-toarray", CallsA37(() => Join37(empty_coll.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToArray())));
        Value("bA37-empty_coll-mixed-count", CallsA37(() => empty_coll.Select(x => SA37(x)).Prepend(7).Append(9).Count()));
        Value("bA37-empty_coll-select-select-count", CallsA37(() => empty_coll.Select(x => SA37(x)).Select(x => x * 2).Append(9).Count()));
        Value("bA37-empty_list-prepend-tolist-cap", CallsA37(() => Cap37(empty_list.Select(x => SA37(x)).Prepend(9).ToList())));
        Value("bA37-empty_list-append-tolist-cap", CallsA37(() => Cap37(empty_list.Select(x => SA37(x)).Append(9).ToList())));
        Value("bA37-empty_list-mixed-tolist-cap", CallsA37(() => Cap37(empty_list.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToList())));
        Value("bA37-empty_list-mixed-toarray", CallsA37(() => Join37(empty_list.Select(x => SA37(x)).Prepend(7).Append(9).Prepend(6).Append(8).ToArray())));
        Value("bA37-empty_list-mixed-count", CallsA37(() => empty_list.Select(x => SA37(x)).Prepend(7).Append(9).Count()));
        Value("bA37-empty_list-select-select-count", CallsA37(() => empty_list.Select(x => SA37(x)).Select(x => x * 2).Append(9).Count()));
    }
}
