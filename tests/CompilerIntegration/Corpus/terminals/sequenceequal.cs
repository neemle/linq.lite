#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 26: SequenceEqual called on a source itself. SequenceEqual.cs decides by the run-time types of the two sequences: two collections are compared by count, two lists by index, anything else by two
// enumerators walked together (first taken before second, both disposed). A comparer that logs its calls and traced sequences show the order of the reads. Baseline against Soft is the only claim.
internal sealed class LogComparerA26 : IEqualityComparer<int>
{
    public bool Equals(int x, int y) { FamilyLog.Log.Add("eq" + x + "," + y); return x == y; }
    public int GetHashCode(int value) => value;
}

internal static partial class Program
{
    static string CallsA26(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }

    [CorpusEntry] static void BatchA26()
    {
        int[] a = { 3, 1, 2 };
        int[] same = { 3, 1, 2 };
        int[] diff = { 3, 1, 5 };
        int[] shorter = { 3, 1 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var lsame = new List<int>(same);
        var ldiff = new List<int>(diff);
        IEnumerable<int> ie = a;
        IEnumerable<int> lazy = a.Where(x => x > 0);
        var cmp = new LogComparerA26();
        Value("bA26-arrays-equal", CallsA26(() => a.SequenceEqual(same)));
        Value("bA26-arrays-diff", CallsA26(() => a.SequenceEqual(diff)));
        Value("bA26-arrays-length", CallsA26(() => a.SequenceEqual(shorter)));
        Value("bA26-arrays-empty", CallsA26(() => none.SequenceEqual(none)));
        Value("bA26-arrays-comparer", CallsA26(() => a.SequenceEqual(same, cmp)));
        Value("bA26-arrays-comparer-diff", CallsA26(() => a.SequenceEqual(diff, cmp)));
        Value("bA26-arrays-null-comparer", CallsA26(() => a.SequenceEqual(same, null)));
        Value("bA26-list-array", CallsA26(() => la.SequenceEqual(same)));
        Value("bA26-array-list", CallsA26(() => a.SequenceEqual(lsame)));
        Value("bA26-lists", CallsA26(() => la.SequenceEqual(ldiff, cmp)));
        Value("bA26-list-length", CallsA26(() => la.SequenceEqual(new List<int> { 3 })));
        Value("bA26-enumerable-first", CallsA26(() => ie.SequenceEqual(same, cmp)));
        Value("bA26-enumerable-second", CallsA26(() => a.SequenceEqual(ie, cmp)));
        Value("bA26-lazy-second", CallsA26(() => a.SequenceEqual(lazy, cmp)));
        Value("bA26-lazy-first", CallsA26(() => lazy.SequenceEqual(a, cmp)));
        Value("bA26-lazy-both-short", CallsA26(() => lazy.SequenceEqual(shorter, cmp)));
        Value("bA26-null-first", CallsA26(() => ((int[])null!).SequenceEqual(same)));
        Value("bA26-null-second", CallsA26(() => a.SequenceEqual((int[])null!)));
        var t1 = new TracedSource<int>("t", 3, 1, 2);
        var t2 = new TracedSource<int>("u", 3, 1, 2);
        var t3 = new TracedSource<int>("v", 3, 9);
        Value("bA26-traced-equal", CallsA26(() => t1.SequenceEqual(t2)));
        Value("bA26-traced-diff", CallsA26(() => t1.SequenceEqual(t3, cmp)));
        Value("bA26-traced-array", CallsA26(() => t1.SequenceEqual(same, cmp)));
        Value("bA26-array-traced", CallsA26(() => a.SequenceEqual(t3, cmp)));
        Value("bA26-traced-first-longer", CallsA26(() => t1.SequenceEqual(shorter)));
        Value("bA26-traced-second-longer", CallsA26(() => t3.SequenceEqual(a)));
        Value("bA26-strings", CallsA26(() => new[] { "a", "B" }.SequenceEqual(new List<string> { "a", "b" }, StringComparer.OrdinalIgnoreCase)));
        Value("bA26-strings-default", CallsA26(() => new[] { "a", "B" }.SequenceEqual(new[] { "a", "b" })));
    }
}
