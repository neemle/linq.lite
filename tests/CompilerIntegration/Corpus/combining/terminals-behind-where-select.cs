#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 18: Count, LongCount, First, Any, ElementAt and a Select after Append, Prepend, DefaultIfEmpty, Concat and Chunk when a Where or Select stands in front of the stage. The iterators in front answer
// GetCount(false) by enumerating and running every predicate and selector, TryGetFirst and TryGetElementAt of a Where by scanning forward, so the calls of the lambdas (logged) are part of the claim; Last, Contains,
// Any over a Select and ElementAt after a Select are answered by the BCL in other ways and stay on it. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA18(Func<object> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentException ? "ArgumentException" : "Exception") + "|" + TakeLog(); }
    }
    static bool WA18(int x, string name = "w") { FamilyLog.Log.Add(name + x); return x > 1; }
    static int SA18(int x, string name = "s") { FamilyLog.Log.Add(name + x); return x * 2; }

    [CorpusEntry] static void BatchA18()
    {
        int[] a = { 1, 2, 3, 4 };
        int[] b = { 5, 6 };
        var la = new List<int>(a);
        int[] none = Array.Empty<int>();
        Value("bA18-where-append-count", CallsA18(() => a.Where(x => WA18(x)).Append(9).Count()));
        Value("bA18-where-prepend-count", CallsA18(() => la.Where(x => WA18(x)).Prepend(9).Count()));
        Value("bA18-where-three-count", CallsA18(() => a.Where(x => WA18(x)).Prepend(9).Append(8).Count()));
        Value("bA18-select-append-count", CallsA18(() => a.Select(x => SA18(x)).Append(9).Count()));
        Value("bA18-select-list-append-count", CallsA18(() => la.Select(x => SA18(x)).Append(9).Count()));
        Value("bA18-where-append-longcount", CallsA18(() => a.Where(x => WA18(x)).Append(9).LongCount()));
        Value("bA18-where-concat-count", CallsA18(() => a.Where(x => WA18(x)).Concat(b).Count()));
        Value("bA18-select-concat-count", CallsA18(() => a.Select(x => SA18(x)).Concat(b).Count()));
        Value("bA18-where-concat-where-count", CallsA18(() => a.Where(x => WA18(x)).Concat(b.Where(x => WA18(x, "v"))).Count()));
        Value("bA18-where-defaultifempty-count", CallsA18(() => a.Where(x => WA18(x)).DefaultIfEmpty().Count()));
        Value("bA18-where-defaultifempty-count-empty", CallsA18(() => a.Where(x => WA18(x + 100, "e") && x > 100).DefaultIfEmpty(7).Count()));
        Value("bA18-select-defaultifempty-count", CallsA18(() => la.Select(x => SA18(x)).DefaultIfEmpty().Count()));
        Value("bA18-where-chunk-count", CallsA18(() => a.Where(x => WA18(x)).Chunk(2).Count()));
        Value("bA18-select-chunk-count", CallsA18(() => la.Select(x => SA18(x)).Chunk(3).Count()));
        Value("bA18-where-append-first", CallsA18(() => a.Where(x => WA18(x)).Append(9).First()));
        Value("bA18-where-append-first-empty", CallsA18(() => a.Where(x => WA18(x) && x > 100).Append(9).First()));
        Value("bA18-where-prepend-first", CallsA18(() => a.Where(x => WA18(x)).Prepend(9).First()));
        Value("bA18-select-prepend-first", CallsA18(() => a.Select(x => SA18(x)).Prepend(9).FirstOrDefault()));
        Value("bA18-select-append-first", CallsA18(() => la.Select(x => SA18(x)).Append(9).First()));
        Value("bA18-where-three-first", CallsA18(() => a.Where(x => WA18(x)).Append(9).Append(8).First()));
        Value("bA18-where-concat-first", CallsA18(() => a.Where(x => WA18(x)).Concat(b).First()));
        Value("bA18-where-concat-first-second", CallsA18(() => a.Where(x => WA18(x) && x > 100).Concat(b).First()));
        Value("bA18-select-concat-first", CallsA18(() => la.Select(x => SA18(x)).Concat(b).First()));
        Value("bA18-where-defaultifempty-first", CallsA18(() => a.Where(x => WA18(x)).DefaultIfEmpty(5).First()));
        Value("bA18-where-defaultifempty-first-empty", CallsA18(() => a.Where(x => WA18(x) && x > 100).DefaultIfEmpty(5).First()));
        Value("bA18-select-defaultifempty-first", CallsA18(() => a.Select(x => SA18(x)).DefaultIfEmpty().First()));
        Value("bA18-where-chunk-first", CallsA18(() => a.Where(x => WA18(x)).Chunk(2).First().Length));
        Value("bA18-select-chunk-first", CallsA18(() => la.Select(x => SA18(x)).Chunk(2).First().Length));
        Value("bA18-where-append-any", CallsA18(() => a.Where(x => WA18(x)).Append(9).Any()));
        Value("bA18-where-append-any-empty", CallsA18(() => a.Where(x => WA18(x) && x > 100).Append(9).Any()));
        Value("bA18-where-prepend-any", CallsA18(() => a.Where(x => WA18(x)).Prepend(9).Any()));
        Value("bA18-where-concat-any", CallsA18(() => a.Where(x => WA18(x)).Concat(b).Any()));
        Value("bA18-where-defaultifempty-any", CallsA18(() => la.Where(x => WA18(x)).DefaultIfEmpty().Any()));
        Value("bA18-where-chunk-any", CallsA18(() => a.Where(x => WA18(x)).Chunk(2).Any()));
        Value("bA18-where-append-elementat", CallsA18(() => a.Where(x => WA18(x)).Append(9).ElementAt(1)));
        Value("bA18-where-append-elementat-item", CallsA18(() => a.Where(x => WA18(x)).Append(9).ElementAt(3)));
        Value("bA18-where-append-elementat-out", CallsA18(() => a.Where(x => WA18(x)).Append(9).ElementAt(4)));
        Value("bA18-where-append-elementat-negative", CallsA18(() => a.Where(x => WA18(x)).Append(9).ElementAtOrDefault(-1)));
        Value("bA18-where-prepend-elementat", CallsA18(() => a.Where(x => WA18(x)).Prepend(9).ElementAt(2)));
        Value("bA18-where-prepend-elementat-first", CallsA18(() => a.Where(x => WA18(x)).Prepend(9).ElementAt(0)));
        Value("bA18-where-concat-elementat", CallsA18(() => a.Where(x => WA18(x)).Concat(b).ElementAt(1)));
        Value("bA18-where-concat-elementat-second", CallsA18(() => a.Where(x => WA18(x)).Concat(b).ElementAt(4)));
        Value("bA18-where-concat-elementat-out", CallsA18(() => a.Where(x => WA18(x)).Concat(b).ElementAt(9)));
        Value("bA18-where-defaultifempty-elementat", CallsA18(() => a.Where(x => WA18(x)).DefaultIfEmpty().ElementAt(1)));
        Value("bA18-where-defaultifempty-elementat-default", CallsA18(() => a.Where(x => WA18(x) && x > 100).DefaultIfEmpty(5).ElementAt(0)));
        Value("bA18-where-chunk-elementat", CallsA18(() => a.Where(x => WA18(x)).Chunk(2).ElementAt(1).Length));
        Value("bA18-select-chunk-elementat", CallsA18(() => a.Select(x => SA18(x)).Chunk(2).ElementAt(1).Length));
        Value("bA18-append-select-count", CallsA18(() => a.Append(9).Select(x => SA18(x)).Count()));
        Value("bA18-prepend-select-count", CallsA18(() => la.Prepend(9).Select(x => SA18(x)).Count()));
        Value("bA18-concat-select-count", CallsA18(() => a.Concat(b).Select(x => SA18(x)).Count()));
        Value("bA18-defaultifempty-select-count", CallsA18(() => none.DefaultIfEmpty(3).Select(x => SA18(x)).Count()));
        Value("bA18-chunk-select-count", CallsA18(() => la.Chunk(3).Select(c => c.Length).Count()));
        Value("bA18-append-select-first", CallsA18(() => a.Append(9).Select(x => SA18(x)).First()));
        Value("bA18-prepend-select-first", CallsA18(() => a.Prepend(9).Select(x => SA18(x)).First()));
        Value("bA18-concat-select-first", CallsA18(() => a.Concat(b).Select(x => SA18(x)).FirstOrDefault()));
        Value("bA18-where-append-select-count", CallsA18(() => a.Where(x => WA18(x)).Append(9).Select(x => SA18(x)).Count()));
        Value("bA18-null-source", CallsA18(() => ((int[])null!).Where(x => WA18(x)).Append(9).Count()));
        Value("bA18-null-predicate", CallsA18(() => a.Where((Func<int, bool>)null!).Append(9).Count()));
    }
}
