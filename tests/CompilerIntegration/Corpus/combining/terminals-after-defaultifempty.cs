#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 11: the terminals the BCL answers from DefaultIfEmpty (DefaultIfEmpty.SpeedOpt.cs) directly after it over an array or a List<T>. A non-empty array is returned by DefaultIfEmpty itself, so the terminal
// runs on the array; an empty array and every List<T> are DefaultIfEmptyIterator over the source. Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA11()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var empty = new List<int>();
        string[] words = { "b", "a" };
        Outcome("bA11-count-array", () => Show(a.DefaultIfEmpty().Count()));
        Outcome("bA11-count-empty-array", () => Show(none.DefaultIfEmpty().Count()));
        Outcome("bA11-count-list", () => Show(la.DefaultIfEmpty(5).Count()));
        Outcome("bA11-count-empty-list", () => Show(empty.DefaultIfEmpty(5).Count()));
        Outcome("bA11-longcount-array", () => Show(a.DefaultIfEmpty().LongCount()));
        Outcome("bA11-longcount-empty", () => Show(none.DefaultIfEmpty().LongCount()));
        Outcome("bA11-longcount-list", () => Show(la.DefaultIfEmpty().LongCount()));
        Outcome("bA11-any-array", () => Show(a.DefaultIfEmpty().Any()));
        Outcome("bA11-any-empty", () => Show(none.DefaultIfEmpty().Any()));
        Outcome("bA11-any-empty-list", () => Show(empty.DefaultIfEmpty().Any()));
        Outcome("bA11-first-array", () => Show(a.DefaultIfEmpty(9).First()));
        Outcome("bA11-first-empty", () => Show(none.DefaultIfEmpty(9).First()));
        Outcome("bA11-first-empty-list", () => Show(empty.DefaultIfEmpty().First()));
        Outcome("bA11-first-list", () => Show(la.DefaultIfEmpty(9).FirstOrDefault()));
        Outcome("bA11-last-array", () => Show(a.DefaultIfEmpty(9).Last()));
        Outcome("bA11-last-empty", () => Show(none.DefaultIfEmpty(9).LastOrDefault()));
        Outcome("bA11-last-list", () => Show(la.DefaultIfEmpty().Last()));
        Outcome("bA11-last-empty-list", () => Show(empty.DefaultIfEmpty(-1).Last()));
        Outcome("bA11-elementat-array", () => Show(a.DefaultIfEmpty().ElementAt(2)));
        Outcome("bA11-elementat-array-out", () => Show(a.DefaultIfEmpty().ElementAt(7)));
        Outcome("bA11-elementat-array-negative", () => Show(a.DefaultIfEmpty().ElementAt(-1)));
        Outcome("bA11-elementatordefault-array-out", () => Show(a.DefaultIfEmpty(5).ElementAtOrDefault(7)));
        Outcome("bA11-elementat-empty-zero", () => Show(none.DefaultIfEmpty(9).ElementAt(0)));
        Outcome("bA11-elementat-empty-one", () => Show(none.DefaultIfEmpty(9).ElementAt(1)));
        Outcome("bA11-elementatordefault-empty-one", () => Show(none.DefaultIfEmpty(9).ElementAtOrDefault(1)));
        Outcome("bA11-elementat-list", () => Show(la.DefaultIfEmpty().ElementAt(3)));
        Outcome("bA11-elementat-list-out", () => Show(la.DefaultIfEmpty().ElementAt(30)));
        Outcome("bA11-elementat-empty-list-zero", () => Show(empty.DefaultIfEmpty(4).ElementAt(0)));
        Outcome("bA11-elementatordefault-empty-list-negative", () => Show(empty.DefaultIfEmpty(4).ElementAtOrDefault(-1)));
        Outcome("bA11-contains-array", () => Show(a.DefaultIfEmpty().Contains(14)));
        Outcome("bA11-contains-array-no", () => Show(a.DefaultIfEmpty().Contains(0)));
        Outcome("bA11-contains-empty-default", () => Show(none.DefaultIfEmpty(9).Contains(9)));
        Outcome("bA11-contains-empty-other", () => Show(none.DefaultIfEmpty(9).Contains(0)));
        Outcome("bA11-contains-empty-list", () => Show(empty.DefaultIfEmpty().Contains(0)));
        Outcome("bA11-contains-list", () => Show(la.DefaultIfEmpty(9).Contains(2)));
        Outcome("bA11-toarray-array", () => Show(a.DefaultIfEmpty().ToArray()));
        Outcome("bA11-toarray-empty", () => Show(none.DefaultIfEmpty(9).ToArray()));
        Outcome("bA11-toarray-list", () => Show(la.DefaultIfEmpty().ToArray()));
        Outcome("bA11-toarray-empty-list", () => Show(empty.DefaultIfEmpty(9).ToArray()));
        Outcome("bA11-toarray-same-instance", () => Show(ReferenceEquals(a.DefaultIfEmpty().ToArray(), a)));
        Outcome("bA11-tolist-array", () => Show(a.DefaultIfEmpty().ToList()));
        Outcome("bA11-tolist-empty", () => Show(none.DefaultIfEmpty(9).ToList()));
        Outcome("bA11-tolist-list", () => Show(la.DefaultIfEmpty().ToList()));
        Outcome("bA11-tolist-empty-list", () => Show(empty.DefaultIfEmpty(9).ToList()));
        Outcome("bA11-strings-first", () => Show(words.DefaultIfEmpty("z").First()));
        Outcome("bA11-strings-null-default", () => Show(new string[0].DefaultIfEmpty().First() == null));
        Outcome("bA11-null-array", () => Show(((int[])null!).DefaultIfEmpty().Count()));
        Outcome("bA11-null-list", () => Show(((List<int>)null!).DefaultIfEmpty().First()));
        Outcome("bA11-default-evaluated", () => { var log = new List<string>(); int Tick() { log.Add("d"); return 3; } var r = Show(empty.DefaultIfEmpty(Tick()).ElementAt(0)); return r + "|" + string.Join(",", log); });
    }
}
