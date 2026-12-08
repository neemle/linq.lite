#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 10: the terminals the BCL answers from the Append and Prepend iterators (AppendPrepend.SpeedOpt.cs) directly after a run of Append and Prepend over an array or a List<T>: Count and Any from the count of the
// source, First, Last and ElementAt from the side of the source that the item is not on (one item) or by enumerating the iterator (more items), Contains testing the items before the source, ToArray and ToList from the count.
// Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA10()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var empty = new List<int>();
        Outcome("bA10-append-count", () => Show(a.Append(5).Count()));
        Outcome("bA10-prepend-count-list", () => Show(la.Prepend(5).Count()));
        Outcome("bA10-three-count", () => Show(la.Append(5).Prepend(6).Append(7).Count()));
        Outcome("bA10-append-longcount", () => Show(a.Append(5).LongCount()));
        Outcome("bA10-three-longcount", () => Show(la.Prepend(5).Prepend(6).Append(7).LongCount()));
        Outcome("bA10-append-any", () => Show(none.Append(5).Any()));
        Outcome("bA10-prepend-any-list", () => Show(empty.Prepend(5).Any()));
        Outcome("bA10-append-first", () => Show(a.Append(5).First()));
        Outcome("bA10-append-first-empty", () => Show(none.Append(5).First()));
        Outcome("bA10-append-first-empty-list", () => Show(empty.Append(5).FirstOrDefault()));
        Outcome("bA10-prepend-first", () => Show(la.Prepend(5).First()));
        Outcome("bA10-three-first-prepends", () => Show(la.Prepend(5).Prepend(6).Append(7).First()));
        Outcome("bA10-three-first-appends", () => Show(la.Append(5).Append(6).Append(7).First()));
        Outcome("bA10-three-first-empty", () => Show(empty.Append(5).Append(6).First()));
        Outcome("bA10-append-last", () => Show(a.Append(5).Last()));
        Outcome("bA10-prepend-last", () => Show(la.Prepend(5).Last()));
        Outcome("bA10-prepend-last-empty", () => Show(none.Prepend(5).LastOrDefault()));
        Outcome("bA10-three-last", () => Show(la.Prepend(5).Append(6).Append(7).Last()));
        Outcome("bA10-three-last-prepends", () => Show(empty.Prepend(5).Prepend(6).Prepend(7).Last()));
        Outcome("bA10-append-elementat-first", () => Show(a.Append(5).ElementAt(0)));
        Outcome("bA10-append-elementat-source", () => Show(a.Append(5).ElementAt(3)));
        Outcome("bA10-append-elementat-item", () => Show(a.Append(5).ElementAt(7)));
        Outcome("bA10-append-elementat-out", () => Show(a.Append(5).ElementAt(8)));
        Outcome("bA10-append-elementat-negative", () => Show(a.Append(5).ElementAt(-1)));
        Outcome("bA10-append-elementatordefault-out", () => Show(a.Append(5).ElementAtOrDefault(9)));
        Outcome("bA10-append-elementat-empty", () => Show(empty.Append(5).ElementAt(0)));
        Outcome("bA10-prepend-elementat-item", () => Show(la.Prepend(5).ElementAt(0)));
        Outcome("bA10-prepend-elementat-source", () => Show(la.Prepend(5).ElementAt(4)));
        Outcome("bA10-prepend-elementat-out", () => Show(la.Prepend(5).ElementAt(8)));
        Outcome("bA10-prepend-elementat-negative", () => Show(la.Prepend(5).ElementAt(-3)));
        Outcome("bA10-prepend-elementat-minvalue", () => Show(la.Prepend(5).ElementAtOrDefault(int.MinValue)));
        Outcome("bA10-three-elementat", () => Show(la.Prepend(5).Prepend(6).Append(7).ElementAt(2)));
        Outcome("bA10-three-elementat-appended", () => Show(la.Prepend(5).Prepend(6).Append(7).ElementAt(9)));
        Outcome("bA10-three-elementat-out", () => Show(la.Prepend(5).Prepend(6).Append(7).ElementAtOrDefault(10)));
        Outcome("bA10-three-elementat-negative", () => Show(la.Append(5).Append(6).ElementAt(-1)));
        Outcome("bA10-append-contains-item", () => Show(a.Append(5).Contains(5)));
        Outcome("bA10-append-contains-source", () => Show(la.Append(5).Contains(14)));
        Outcome("bA10-append-contains-no", () => Show(la.Append(5).Contains(99)));
        Outcome("bA10-three-contains-prepended", () => Show(la.Prepend(8).Prepend(9).Append(7).Contains(8)));
        Outcome("bA10-three-contains-no", () => Show(a.Prepend(8).Prepend(9).Append(7).Contains(100)));
        Outcome("bA10-append-toarray", () => Show(a.Append(5).ToArray()));
        Outcome("bA10-prepend-toarray-list", () => Show(la.Prepend(5).ToArray()));
        Outcome("bA10-three-toarray", () => Show(a.Prepend(5).Prepend(6).Append(7).Append(8).ToArray()));
        Outcome("bA10-three-toarray-empty", () => Show(none.Append(5).Prepend(6).Append(7).ToArray()));
        Outcome("bA10-append-tolist", () => Show(a.Append(5).ToList()));
        Outcome("bA10-append-tolist-empty", () => Show(empty.Append(5).ToList()));
        Outcome("bA10-prepend-tolist", () => Show(la.Prepend(5).ToList()));
        Outcome("bA10-three-tolist", () => Show(la.Prepend(5).Prepend(6).Append(7).Append(8).ToList()));
        Outcome("bA10-null-array", () => Show(((int[])null!).Append(5).Count()));
        Outcome("bA10-null-list", () => Show(((List<int>)null!).Prepend(5).First()));
        Outcome("bA10-strings", () => Show(new[] { "a", "b" }.Append("c").Prepend("z").ToArray()));
        Outcome("bA10-nullable-item", () => Show(new List<string?> { "a" }.Append(null).Last() == null));
        Outcome("bA10-arguments-order", () => { var log = new List<string>(); int Tick(string name, int value) { log.Add(name); return value; } var r = Show(la.Append(Tick("a", 1)).Prepend(Tick("b", 2)).ElementAt(Tick("i", 1))); return r + "|" + string.Join(",", log); });
        Outcome("bA10-deferred-mutation", () => { var q = la.Append(5); la.Add(100); var r = Show(q.Count()); la.RemoveAt(la.Count - 1); return r; });
        Outcome("bA10-sorted-source-list", () => Show(new SortedList<int, int>().Count));
    }
}
