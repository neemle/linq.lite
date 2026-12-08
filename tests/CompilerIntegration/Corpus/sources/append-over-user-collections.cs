#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 34: Append, Prepend and DefaultIfEmpty over a sealed collection of the project (an ICollection<T> that logs Count, CopyTo, Contains and the enumerator, and an IList<T> that also logs its indexer). The
// run-time type is that class, so the BCL reads it through ICollection<T> (Count and CopyTo for ToArray and ToList, Count for Count and Any, Contains) and through IList<T> for First, Last and ElementAt: the logged accesses are
// part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA34(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }
    static string Join34<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));

    [CorpusEntry] static void BatchA34()
    {
        var c = new TracedCollection<int>("c", 4, 1, 3);
        var none = new TracedCollection<int>("e");
        var l = new TracedList<int>("l", 4, 1, 3);
        var lnone = new TracedList<int>("n");
        Value("bA34-collection-append-toarray", CallsA34(() => Join34(c.Append(9).ToArray())));
        Value("bA34-collection-prepend-tolist", CallsA34(() => Join34(c.Prepend(9).ToList())));
        Value("bA34-collection-append-count", CallsA34(() => c.Append(9).Count()));
        Value("bA34-collection-append-any", CallsA34(() => none.Append(9).Any()));
        Value("bA34-collection-prepend-contains", CallsA34(() => c.Prepend(9).Contains(3)));
        Value("bA34-collection-prepend-contains-added", CallsA34(() => c.Prepend(9).Contains(9)));
        Value("bA34-collection-run-toarray", CallsA34(() => Join34(c.Append(8).Prepend(9).ToArray())));
        Value("bA34-collection-run-tolist", CallsA34(() => Join34(c.Prepend(7).Append(8).Append(9).ToList())));
        Value("bA34-collection-empty-append-toarray", CallsA34(() => Join34(none.Append(9).ToArray())));
        Value("bA34-collection-empty-prepend-tolist", CallsA34(() => Join34(none.Prepend(9).ToList())));
        Value("bA34-collection-defaultifempty-toarray", CallsA34(() => Join34(c.DefaultIfEmpty(5).ToArray())));
        Value("bA34-collection-defaultifempty-empty-toarray", CallsA34(() => Join34(none.DefaultIfEmpty(5).ToArray())));
        Value("bA34-collection-defaultifempty-tolist", CallsA34(() => Join34(c.DefaultIfEmpty().ToList())));
        Value("bA34-collection-defaultifempty-empty-tolist", CallsA34(() => Join34(none.DefaultIfEmpty(5).ToList())));
        Value("bA34-collection-defaultifempty-count", CallsA34(() => none.DefaultIfEmpty(5).Count()));
        Value("bA34-collection-defaultifempty-contains", CallsA34(() => c.DefaultIfEmpty(5).Contains(1)));
        Value("bA34-collection-null", CallsA34(() => Join34(((TracedCollection<int>)null!).Append(9).ToArray())));
        Value("bA34-list-append-toarray", CallsA34(() => Join34(l.Append(9).ToArray())));
        Value("bA34-list-prepend-tolist", CallsA34(() => Join34(l.Prepend(9).ToList())));
        Value("bA34-list-append-first", CallsA34(() => l.Append(9).First()));
        Value("bA34-list-append-first-empty", CallsA34(() => lnone.Append(9).First()));
        Value("bA34-list-prepend-last", CallsA34(() => l.Prepend(9).Last()));
        Value("bA34-list-append-elementat", CallsA34(() => l.Append(9).ElementAt(3)));
        Value("bA34-list-run-elementat", CallsA34(() => l.Prepend(8).Append(9).ElementAt(2)));
        Value("bA34-list-append-count", CallsA34(() => l.Append(9).Count()));
        Value("bA34-list-defaultifempty-first", CallsA34(() => lnone.DefaultIfEmpty(5).First()));
        Value("bA34-list-defaultifempty-last", CallsA34(() => l.DefaultIfEmpty(5).Last()));
        Value("bA34-list-defaultifempty-elementat", CallsA34(() => l.DefaultIfEmpty(5).ElementAt(1)));
        Value("bA34-list-defaultifempty-toarray", CallsA34(() => Join34(l.DefaultIfEmpty(5).ToArray())));
    }
}
