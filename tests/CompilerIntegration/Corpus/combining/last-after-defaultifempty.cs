#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 9: Last and LastOrDefault with a predicate after DefaultIfEmpty. DefaultIfEmpty returns a non-empty array itself (DefaultIfEmpty.cs), and Last with a predicate scans an IList from its end
// (Last.cs TryGetLast): the predicate is called from the last element backwards and stops at the first match. Every other source reaches Last as an iterator, which is scanned forward to the end.
// The log of the predicate calls is part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA9(Func<object> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }

    [CorpusEntry] static void BatchA9()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        var la = new List<int>(a);
        int[] none = Array.Empty<int>();
        var emptyList = new List<int>();
        Value("bA9-array-last", CallsA9(() => a.DefaultIfEmpty().Last(x => { FamilyLog.Log.Add("p" + x); return x < 4; })));
        Value("bA9-array-last-first-element", CallsA9(() => a.DefaultIfEmpty().Last(x => { FamilyLog.Log.Add("p" + x); return x == 4; })));
        Value("bA9-array-last-none-match", CallsA9(() => a.DefaultIfEmpty().Last(x => { FamilyLog.Log.Add("p" + x); return x > 100; })));
        Value("bA9-array-lastordefault", CallsA9(() => a.DefaultIfEmpty(5).LastOrDefault(x => { FamilyLog.Log.Add("p" + x); return x > 100; })));
        Value("bA9-array-lastordefault-default-arg", CallsA9(() => a.DefaultIfEmpty().LastOrDefault(x => { FamilyLog.Log.Add("p" + x); return x > 100; }, -7)));
        Value("bA9-array-lastordefault-found", CallsA9(() => a.DefaultIfEmpty(5).LastOrDefault(x => { FamilyLog.Log.Add("p" + x); return x == 1; })));
        Value("bA9-empty-array-default-matches", CallsA9(() => none.DefaultIfEmpty(9).Last(x => { FamilyLog.Log.Add("p" + x); return x == 9; })));
        Value("bA9-empty-array-default-no-match", CallsA9(() => none.DefaultIfEmpty(9).Last(x => { FamilyLog.Log.Add("p" + x); return x == 1; })));
        Value("bA9-empty-array-lastordefault", CallsA9(() => none.DefaultIfEmpty().LastOrDefault(x => { FamilyLog.Log.Add("p" + x); return x == 1; })));
        Value("bA9-list-last", CallsA9(() => la.DefaultIfEmpty().Last(x => { FamilyLog.Log.Add("p" + x); return x < 4; })));
        Value("bA9-list-lastordefault", CallsA9(() => la.DefaultIfEmpty(3).LastOrDefault(x => { FamilyLog.Log.Add("p" + x); return x > 100; })));
        Value("bA9-empty-list-last", CallsA9(() => emptyList.DefaultIfEmpty(8).Last(x => { FamilyLog.Log.Add("p" + x); return x == 8; })));
        Value("bA9-upstream-where-last", CallsA9(() => a.Where(x => x > 1).DefaultIfEmpty().Last(x => { FamilyLog.Log.Add("p" + x); return x < 4; })));
        Value("bA9-upstream-where-filters-all", CallsA9(() => a.Where(x => x > 100).DefaultIfEmpty(6).Last(x => { FamilyLog.Log.Add("p" + x); return x == 6; })));
        Value("bA9-downstream-where-last", CallsA9(() => a.DefaultIfEmpty().Where(x => x > 1).Last(x => { FamilyLog.Log.Add("p" + x); return x < 4; })));
        Value("bA9-array-last-null-predicate", CallsA9(() => a.DefaultIfEmpty().Last(null!)));
        Value("bA9-array-null-source", CallsA9(() => ((int[])null!).DefaultIfEmpty().Last(x => true)));
        Value("bA9-array-last-throws", CallsA9(() => a.DefaultIfEmpty().Last(x => 12 / (x - 4) > 0)));
        Value("bA9-strings", CallsA9(() => new[] { "a", "bb", "c" }.DefaultIfEmpty().Last(s => { FamilyLog.Log.Add("p" + s); return s!.Length == 1; })));
        Value("bA9-traced-list", CallsA9(() => { var t = new TracedSource<int>("t", 1, 2, 3); var r = t.DefaultIfEmpty().Last(x => x < 3); return r + "|" + TakeLog(); }));
    }
}
