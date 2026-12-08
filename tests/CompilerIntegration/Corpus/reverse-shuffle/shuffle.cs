#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 6: operators after Shuffle (Shuffle.SpeedOpt.cs). The order is random by design, so a row prints what does not depend on it: membership of the picked element, the count of a sample, the
// distinct elements of a sample, the calls of the lambdas (the whole source is read), and the exceptions. Baseline against Soft is the only claim.
internal static partial class Program
{
    static bool InA6(int value, int[] set) => Array.IndexOf(set, value) >= 0;
    static string LogA6(Func<object> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentException ? "ArgumentException" : e is InvalidOperationException ? "InvalidOperationException" : "Exception") + (e is ArgumentException argument ? "(" + argument.ParamName + ")" : "") + "|" + TakeLog(); }
    }

    [CorpusEntry] static void BatchA6()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] bigs = { 4, 3, 2, 4, 14 };
        var list = new List<int>(a);
        var empty = new List<int>();
        int[] none = Array.Empty<int>();
        int k = 2;
        int negative = -1;
        // Count: the count of the chain before Shuffle, whatever it is.
        Outcome("bA6-count-where", () => Show(a.Where(x => x > 1).Shuffle().Count()));
        Outcome("bA6-count-select", () => Show(a.Select(x => x * 2).Shuffle().Count()));
        Outcome("bA6-count-array", () => Show(a.Shuffle().Count()));
        Outcome("bA6-count-list", () => Show(list.Shuffle().Count()));
        Outcome("bA6-count-empty", () => Show(none.Shuffle().Count()));
        Outcome("bA6-count-null", () => Show(((int[])null!).Shuffle().Count()));
        Value("bA6-count-calls", LogA6(() => a.Where(x => { FamilyLog.Log.Add("w" + x); return x > 1; }).Shuffle().Count()));
        Value("bA6-count-select-calls", LogA6(() => a.Select(x => { FamilyLog.Log.Add("s" + x); return x; }).Shuffle().Count()));
        // The element operators over a source that is an array or a list: a random index into the IList.
        Outcome("bA6-array-first", () => Show(InA6(a.Shuffle().First(), a)));
        Outcome("bA6-array-last", () => Show(InA6(a.Shuffle().Last(), a)));
        Outcome("bA6-array-elementat", () => Show(InA6(a.Shuffle().ElementAt(3), a)));
        Outcome("bA6-array-elementat-local", () => Show(InA6(list.Shuffle().ElementAt(k), a)));
        Outcome("bA6-array-elementat-out", () => Show(a.Shuffle().ElementAt(99)));
        Outcome("bA6-array-elementat-negative", () => Show(a.Shuffle().ElementAt(negative)));
        Outcome("bA6-array-elementatordefault-out", () => Show(a.Shuffle().ElementAtOrDefault(99)));
        Outcome("bA6-array-elementatordefault-negative", () => Show(list.Shuffle().ElementAtOrDefault(negative)));
        Outcome("bA6-array-firstordefault", () => Show(InA6(a.Shuffle().FirstOrDefault(), a)));
        Outcome("bA6-array-lastordefault", () => Show(InA6(list.Shuffle().LastOrDefault(), a)));
        Outcome("bA6-array-any", () => Show(a.Shuffle().Any()));
        Outcome("bA6-list-any", () => Show(list.Shuffle().Any()));
        Outcome("bA6-empty-array-first", () => Show(none.Shuffle().First()));
        Outcome("bA6-empty-array-any", () => Show(none.Shuffle().Any()));
        Outcome("bA6-empty-list-first", () => Show(empty.Shuffle().First()));
        Outcome("bA6-empty-list-firstordefault", () => Show(empty.Shuffle().FirstOrDefault()));
        Outcome("bA6-empty-list-last", () => Show(empty.Shuffle().Last()));
        Outcome("bA6-empty-list-elementat", () => Show(empty.Shuffle().ElementAt(0)));
        Outcome("bA6-empty-list-any", () => Show(empty.Shuffle().Any()));
        Outcome("bA6-null-first", () => Show(((List<int>)null!).Shuffle().First()));
        Outcome("bA6-null-any", () => Show(((int[])null!).Shuffle().Any()));
        Outcome("bA6-null-elementat", () => Show(((int[])null!).Shuffle().ElementAt(1)));
        // Over a Where (no cheap count, no IList): a reservoir of one is sampled from the whole source.
        Outcome("bA6-where-first", () => Show(InA6(a.Where(x => x > 1).Shuffle().First(), bigs)));
        Outcome("bA6-where-last", () => Show(InA6(a.Where(x => x > 1).Shuffle().Last(), bigs)));
        Outcome("bA6-where-firstordefault", () => Show(InA6(list.Where(x => x > 1).Shuffle().FirstOrDefault(), bigs)));
        Outcome("bA6-where-lastordefault", () => Show(InA6(list.Where(x => x > 1).Shuffle().LastOrDefault(), bigs)));
        Outcome("bA6-where-first-empty", () => Show(a.Where(x => x > 100).Shuffle().First()));
        Outcome("bA6-where-firstordefault-empty", () => Show(a.Where(x => x > 100).Shuffle().FirstOrDefault()));
        Outcome("bA6-where-last-empty", () => Show(a.Where(x => x > 100).Shuffle().Last()));
        Outcome("bA6-where-any", () => Show(a.Where(x => x > 1).Shuffle().Any()));
        Outcome("bA6-where-any-empty", () => Show(a.Where(x => x > 100).Shuffle().Any()));
        Outcome("bA6-where-elementat", () => Show(InA6(a.Where(x => x > 1).Shuffle().ElementAt(2), bigs)));
        Outcome("bA6-where-elementat-last-index", () => Show(InA6(a.Where(x => x > 1).Shuffle().ElementAt(4), bigs)));
        Outcome("bA6-where-elementat-out", () => Show(a.Where(x => x > 1).Shuffle().ElementAt(5)));
        Outcome("bA6-where-elementatordefault-out", () => Show(a.Where(x => x > 1).Shuffle().ElementAtOrDefault(5)));
        Outcome("bA6-where-elementatordefault-in", () => Show(InA6(a.Where(x => x > 1).Shuffle().ElementAtOrDefault(0), bigs)));
        Outcome("bA6-where-select-first", () => Show(InA6(a.Where(x => x > 1).Select(x => x + 1).Shuffle().First(), new[] { 5, 4, 3, 5, 15 })));
        Outcome("bA6-where-select-any", () => Show(list.Where(x => x > 1).Select(x => x + 1).Shuffle().Any()));
        Outcome("bA6-where-null", () => Show(((int[])null!).Where(x => x > 1).Shuffle().First()));
        Value("bA6-where-first-calls", LogA6(() => a.Where(x => { FamilyLog.Log.Add("w" + x); return x > 1; }).Shuffle().First() * 0));
        Value("bA6-where-select-calls", LogA6(() => a.Where(x => { FamilyLog.Log.Add("w" + x); return x > 2; }).Select(x => { FamilyLog.Log.Add("s" + x); return x; }).Shuffle().First() * 0));
        Value("bA6-where-any-calls", LogA6(() => a.Where(x => { FamilyLog.Log.Add("w" + x); return x > 1; }).Shuffle().Any()));
        Value("bA6-where-elementat-calls", LogA6(() => a.Where(x => { FamilyLog.Log.Add("w" + x); return true; }).Shuffle().ElementAt(1) * 0));
        Value("bA6-where-throws", LogA6(() => a.Where(x => 12 / (x - 3) > 0).Shuffle().First()));
        Outcome("bA6-where-traced", () => Show(InA6(new TracedSource<int>("t", 1, 2, 3, 4).Where(x => x > 1).Shuffle().First(), new[] { 2, 3, 4 }))); Value("bA6-where-traced-log", TakeLog());
        Outcome("bA6-takewhile-first", () => Show(InA6(a.TakeWhile(x => x != 2).Shuffle().First(), new[] { 4, 1, 3, 1 })));
        // Take(n) after Shuffle over a Where: ShuffleTakeIterator samples a reservoir of n.
        Outcome("bA6-take-toarray-length", () => Show(a.Where(x => x > 1).Shuffle().Take(2).ToArray().Length));
        Outcome("bA6-take-toarray-members", () => Show(a.Where(x => x > 1).Shuffle().Take(3).ToArray().All(x => InA6(x, bigs))));
        Outcome("bA6-take-toarray-distinct-positions", () => Show(a.Where(x => x != 4).Select(x => x * 10).Shuffle().Take(3).ToArray().Sum() > 0));
        Outcome("bA6-take-toarray-more", () => Show(a.Where(x => x > 1).Shuffle().Take(50).ToArray().Sum()));
        Outcome("bA6-take-toarray-all", () => Show(a.Where(x => x > 1).Shuffle().Take(5).ToArray().Sum()));
        Outcome("bA6-take-toarray-empty", () => Show(a.Where(x => x > 100).Shuffle().Take(3).ToArray().Length));
        Outcome("bA6-take-tolist-length", () => Show(list.Where(x => x > 1).Shuffle().Take(2).ToList().Count));
        Outcome("bA6-take-tolist-more", () => Show(list.Where(x => x > 1).Shuffle().Take(50).ToList().Sum()));
        Outcome("bA6-take-tolist-empty", () => Show(list.Where(x => x > 100).Shuffle().Take(3).ToList().Count));
        Outcome("bA6-take-one", () => Show(a.Where(x => x > 1).Shuffle().Take(1).ToArray().All(x => InA6(x, bigs))));
        Outcome("bA6-take-count", () => Show(a.Where(x => x > 1).Shuffle().Take(2).Count()));
        Outcome("bA6-take-count-more", () => Show(a.Where(x => x > 1).Shuffle().Take(50).Count()));
        Outcome("bA6-take-count-zero", () => Show(a.Where(x => x > 1).Shuffle().Take(0).Count()));
        Outcome("bA6-take-count-variable", () => Show(a.Where(x => x > 1).Shuffle().Take(k).Count()));
        Outcome("bA6-take-first", () => Show(InA6(a.Where(x => x > 1).Shuffle().Take(2).First(), bigs)));
        Outcome("bA6-take-last", () => Show(InA6(a.Where(x => x > 1).Shuffle().Take(2).Last(), bigs)));
        Outcome("bA6-take-first-empty", () => Show(a.Where(x => x > 100).Shuffle().Take(2).First()));
        Outcome("bA6-take-firstordefault-empty", () => Show(a.Where(x => x > 100).Shuffle().Take(2).FirstOrDefault()));
        Outcome("bA6-take-any", () => Show(a.Where(x => x > 1).Shuffle().Take(2).Any()));
        Outcome("bA6-take-any-empty", () => Show(a.Where(x => x > 100).Shuffle().Take(2).Any()));
        Outcome("bA6-take-elementat-in", () => Show(InA6(a.Where(x => x > 1).Shuffle().Take(3).ElementAt(1), bigs)));
        Outcome("bA6-take-elementat-out", () => Show(a.Where(x => x > 1).Shuffle().Take(3).ElementAt(3)));
        Outcome("bA6-take-elementatordefault-out", () => Show(a.Where(x => x > 1).Shuffle().Take(3).ElementAtOrDefault(3)));
        Value("bA6-take-calls", LogA6(() => a.Where(x => { FamilyLog.Log.Add("w" + x); return x > 1; }).Shuffle().Take(2).ToArray().Length));
        Value("bA6-take-first-calls", LogA6(() => a.Where(x => { FamilyLog.Log.Add("w" + x); return x > 1; }).Shuffle().Take(2).First() * 0));
        Outcome("bA6-take-null", () => Show(((int[])null!).Where(x => x > 1).Shuffle().Take(2).ToArray()));
        Outcome("bA6-take-traced", () => Show(new TracedSource<int>("t", 1, 2, 3, 4).Where(x => x > 1).Shuffle().Take(2).ToArray().Length)); Value("bA6-take-traced-log", TakeLog());
    }
}
