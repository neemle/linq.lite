#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 19: Last, Contains, Any and ElementAt after Append, Prepend, DefaultIfEmpty and Concat with a Where or a Select over an array or a List<T> in front. The iterators answer by asking each other (TryGetLast of a
// Where scans from the end, a Select calls its selector once for First, Last and ElementAt and none for a cheap count, AppendPrepend answers Last and an appended first element without asking the source, Contains tests
// the added items before the source), so the logged calls of the lambdas are part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA19(Func<object> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentException ? "ArgumentException" : "Exception") + "|" + TakeLog(); }
    }
    static bool WA19(int x) { FamilyLog.Log.Add("w" + x); return x > 1; }
    static int SA19(int x) { FamilyLog.Log.Add("s" + x); return x * 2; }

    [CorpusEntry] static void BatchA19()
    {
        int[] a = { 1, 2, 3, 4 };
        int[] b = { 5, 6 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        int[] none = Array.Empty<int>();
        var empty = new List<int>();
        int k = 2;
        // Where in front: Last and Contains.
        Value("bA19-where-append-last", CallsA19(() => a.Where(x => WA19(x)).Append(9).Last()));
        Value("bA19-where-prepend-last", CallsA19(() => a.Where(x => WA19(x)).Prepend(9).Last()));
        Value("bA19-where-prepend-last-list", CallsA19(() => la.Where(x => WA19(x)).Prepend(9).Last()));
        Value("bA19-where-prepend-last-none", CallsA19(() => a.Where(x => WA19(x) && x > 100).Prepend(9).Last()));
        Value("bA19-where-three-last", CallsA19(() => a.Where(x => WA19(x)).Prepend(9).Append(8).Prepend(7).Last()));
        Value("bA19-where-three-last-prepends", CallsA19(() => a.Where(x => WA19(x)).Prepend(9).Prepend(8).Last()));
        Value("bA19-where-append-lastordefault", CallsA19(() => a.Where(x => WA19(x)).Append(9).LastOrDefault()));
        Value("bA19-where-defaultifempty-last", CallsA19(() => a.Where(x => WA19(x)).DefaultIfEmpty().Last()));
        Value("bA19-where-defaultifempty-last-none", CallsA19(() => a.Where(x => WA19(x) && x > 100).DefaultIfEmpty(5).Last()));
        Value("bA19-where-defaultifempty-last-list", CallsA19(() => la.Where(x => WA19(x)).DefaultIfEmpty(5).Last()));
        Value("bA19-where-concat-last", CallsA19(() => a.Where(x => WA19(x)).Concat(b).Last()));
        Value("bA19-where-concat-last-empty-second", CallsA19(() => a.Where(x => WA19(x)).Concat(none).Last()));
        Value("bA19-where-concat-last-empty-second-list", CallsA19(() => a.Where(x => WA19(x)).Concat(empty).Last()));
        Value("bA19-where-concat-last-nothing", CallsA19(() => a.Where(x => WA19(x) && x > 100).Concat(empty).Last()));
        Value("bA19-where-concat-lastordefault-nothing", CallsA19(() => a.Where(x => WA19(x) && x > 100).Concat(empty).LastOrDefault()));
        Value("bA19-where-append-contains-item", CallsA19(() => a.Where(x => WA19(x)).Append(9).Contains(9)));
        Value("bA19-where-append-contains-source", CallsA19(() => a.Where(x => WA19(x)).Append(9).Contains(3)));
        Value("bA19-where-append-contains-no", CallsA19(() => a.Where(x => WA19(x)).Append(9).Contains(100)));
        Value("bA19-where-prepend-contains-source", CallsA19(() => la.Where(x => WA19(x)).Prepend(9).Contains(4)));
        Value("bA19-where-three-contains-item", CallsA19(() => a.Where(x => WA19(x)).Prepend(9).Append(8).Contains(8)));
        Value("bA19-where-three-contains-prepended", CallsA19(() => a.Where(x => WA19(x)).Prepend(9).Append(8).Contains(9)));
        Value("bA19-where-three-contains-source", CallsA19(() => a.Where(x => WA19(x)).Prepend(9).Append(8).Contains(2)));
        Value("bA19-where-defaultifempty-contains", CallsA19(() => a.Where(x => WA19(x)).DefaultIfEmpty(5).Contains(3)));
        Value("bA19-where-defaultifempty-contains-default", CallsA19(() => a.Where(x => WA19(x) && x > 100).DefaultIfEmpty(5).Contains(5)));
        Value("bA19-where-defaultifempty-contains-none", CallsA19(() => a.Where(x => WA19(x)).DefaultIfEmpty(5).Contains(5)));
        Value("bA19-where-concat-contains-first", CallsA19(() => a.Where(x => WA19(x)).Concat(b).Contains(3)));
        Value("bA19-where-concat-contains-second", CallsA19(() => a.Where(x => WA19(x)).Concat(lb).Contains(6)));
        Value("bA19-where-concat-contains-no", CallsA19(() => la.Where(x => WA19(x)).Concat(b).Contains(100)));
        // Select in front: Last, Contains, Any and ElementAt.
        Value("bA19-select-append-last", CallsA19(() => a.Select(x => SA19(x)).Append(9).Last()));
        Value("bA19-select-prepend-last", CallsA19(() => a.Select(x => SA19(x)).Prepend(9).Last()));
        Value("bA19-select-prepend-last-list", CallsA19(() => la.Select(x => SA19(x)).Prepend(9).Last()));
        Value("bA19-select-three-last", CallsA19(() => a.Select(x => SA19(x)).Prepend(9).Prepend(8).Last()));
        Value("bA19-select-three-last-appends", CallsA19(() => a.Select(x => SA19(x)).Append(9).Append(8).Last()));
        Value("bA19-select-defaultifempty-last", CallsA19(() => a.Select(x => SA19(x)).DefaultIfEmpty().Last()));
        Value("bA19-select-defaultifempty-last-list", CallsA19(() => la.Select(x => SA19(x)).DefaultIfEmpty(5).Last()));
        Value("bA19-select-defaultifempty-last-empty", CallsA19(() => empty.Select(x => SA19(x)).DefaultIfEmpty(5).Last()));
        Value("bA19-select-concat-last", CallsA19(() => a.Select(x => SA19(x)).Concat(b).Last()));
        Value("bA19-select-concat-last-empty-second", CallsA19(() => a.Select(x => SA19(x)).Concat(empty).Last()));
        Value("bA19-select-append-contains", CallsA19(() => a.Select(x => SA19(x)).Append(9).Contains(6)));
        Value("bA19-select-append-contains-item", CallsA19(() => a.Select(x => SA19(x)).Append(9).Contains(9)));
        Value("bA19-select-prepend-contains-list", CallsA19(() => la.Select(x => SA19(x)).Prepend(9).Contains(8)));
        Value("bA19-select-three-contains", CallsA19(() => a.Select(x => SA19(x)).Prepend(9).Append(8).Contains(4)));
        Value("bA19-select-defaultifempty-contains", CallsA19(() => a.Select(x => SA19(x)).DefaultIfEmpty(5).Contains(6)));
        Value("bA19-select-defaultifempty-contains-default", CallsA19(() => empty.Select(x => SA19(x)).DefaultIfEmpty(5).Contains(5)));
        Value("bA19-select-defaultifempty-contains-no", CallsA19(() => a.Select(x => SA19(x)).DefaultIfEmpty(5).Contains(5)));
        Value("bA19-select-concat-contains", CallsA19(() => a.Select(x => SA19(x)).Concat(b).Contains(8)));
        Value("bA19-select-concat-contains-second", CallsA19(() => a.Select(x => SA19(x)).Concat(b).Contains(6)));
        Value("bA19-select-append-any", CallsA19(() => a.Select(x => SA19(x)).Append(9).Any()));
        Value("bA19-select-prepend-any-list", CallsA19(() => la.Select(x => SA19(x)).Prepend(9).Any()));
        Value("bA19-select-three-any", CallsA19(() => a.Select(x => SA19(x)).Prepend(9).Append(8).Any()));
        Value("bA19-select-defaultifempty-any", CallsA19(() => a.Select(x => SA19(x)).DefaultIfEmpty().Any()));
        Value("bA19-select-defaultifempty-any-empty", CallsA19(() => empty.Select(x => SA19(x)).DefaultIfEmpty().Any()));
        Value("bA19-select-concat-any", CallsA19(() => a.Select(x => SA19(x)).Concat(b).Any()));
        Value("bA19-select-concat-any-empty", CallsA19(() => empty.Select(x => SA19(x)).Concat(empty).Any()));
        Value("bA19-select-append-elementat", CallsA19(() => a.Select(x => SA19(x)).Append(9).ElementAt(2)));
        Value("bA19-select-append-elementat-first", CallsA19(() => a.Select(x => SA19(x)).Append(9).ElementAt(0)));
        Value("bA19-select-append-elementat-item", CallsA19(() => a.Select(x => SA19(x)).Append(9).ElementAt(4)));
        Value("bA19-select-append-elementat-out", CallsA19(() => a.Select(x => SA19(x)).Append(9).ElementAt(5)));
        Value("bA19-select-append-elementat-negative", CallsA19(() => a.Select(x => SA19(x)).Append(9).ElementAtOrDefault(-1)));
        Value("bA19-select-prepend-elementat", CallsA19(() => a.Select(x => SA19(x)).Prepend(9).ElementAt(2)));
        Value("bA19-select-prepend-elementat-first", CallsA19(() => a.Select(x => SA19(x)).Prepend(9).ElementAt(0)));
        Value("bA19-select-prepend-elementat-out", CallsA19(() => la.Select(x => SA19(x)).Prepend(9).ElementAt(9)));
        Value("bA19-select-prepend-elementat-variable", CallsA19(() => la.Select(x => SA19(x)).Prepend(9).ElementAt(k)));
        Value("bA19-select-three-elementat", CallsA19(() => a.Select(x => SA19(x)).Prepend(9).Append(8).ElementAt(2)));
        Value("bA19-select-defaultifempty-elementat", CallsA19(() => a.Select(x => SA19(x)).DefaultIfEmpty().ElementAt(2)));
        Value("bA19-select-defaultifempty-elementat-default", CallsA19(() => empty.Select(x => SA19(x)).DefaultIfEmpty(7).ElementAt(0)));
        Value("bA19-select-defaultifempty-elementat-out", CallsA19(() => empty.Select(x => SA19(x)).DefaultIfEmpty(7).ElementAt(1)));
        Value("bA19-select-concat-elementat-first", CallsA19(() => a.Select(x => SA19(x)).Concat(b).ElementAt(1)));
        Value("bA19-select-concat-elementat-second", CallsA19(() => a.Select(x => SA19(x)).Concat(b).ElementAt(4)));
        Value("bA19-select-concat-elementat-out", CallsA19(() => a.Select(x => SA19(x)).Concat(b).ElementAt(6)));
        Value("bA19-select-concat-elementat-negative", CallsA19(() => a.Select(x => SA19(x)).Concat(b).ElementAtOrDefault(-1)));
        Value("bA19-null-source", CallsA19(() => ((int[])null!).Where(x => WA19(x)).Append(9).Last()));
        Value("bA19-null-operand", CallsA19(() => a.Where(x => WA19(x)).Concat((int[])null!).Last()));
    }
}
