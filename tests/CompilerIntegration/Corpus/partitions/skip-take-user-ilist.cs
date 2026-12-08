#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 20: Skip, Take and Select over a sealed class of the project that implements IList<T> (TracedList<T>, Round6Support.cs) and is no List<T>. No BCL iterator can be that object, so Skip and Take take the
// IList<T> partition path (SpeedOptimizedSkipIterator, SpeedOptimizedTakeIterator) and read the source through its interface members: the logged Count, indexer, CopyTo and GetEnumerator calls are part of the claim.
// Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA20(Func<object> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentException ? "ArgumentException" : "Exception") + "|" + TakeLog(); }
    }

    [CorpusEntry] static void BatchA20()
    {
        var t = new TracedList<int>("t", 1, 2, 3, 4, 5);
        var e = new TracedList<int>("e");
        Value("bA20-skip-count", CallsA20(() => t.Skip(1).Count()));
        Value("bA20-skip-any", CallsA20(() => t.Skip(1).Any()));
        Value("bA20-skip-any-beyond", CallsA20(() => t.Skip(10).Any()));
        Value("bA20-skip-first", CallsA20(() => t.Skip(2).First()));
        Value("bA20-skip-firstordefault-beyond", CallsA20(() => t.Skip(10).FirstOrDefault()));
        Value("bA20-skip-last", CallsA20(() => t.Skip(2).Last()));
        Value("bA20-skip-elementat", CallsA20(() => t.Skip(1).ElementAt(2)));
        Value("bA20-skip-elementat-out", CallsA20(() => t.Skip(1).ElementAt(9)));
        Value("bA20-skip-toarray", CallsA20(() => t.Skip(1).ToArray().Length));
        Value("bA20-skip-tolist", CallsA20(() => t.Skip(1).ToList().Count));
        Value("bA20-take-count", CallsA20(() => t.Take(2).Count()));
        Value("bA20-take-first", CallsA20(() => t.Take(2).First()));
        Value("bA20-take-last", CallsA20(() => t.Take(2).Last()));
        Value("bA20-take-toarray", CallsA20(() => t.Take(3).ToArray().Length));
        Value("bA20-take-tolist", CallsA20(() => t.Take(30).ToList().Count));
        Value("bA20-take-zero", CallsA20(() => t.Take(0).Count()));
        Value("bA20-skip-take-toarray", CallsA20(() => t.Skip(1).Take(3).ToArray().Length));
        Value("bA20-skip-take-count", CallsA20(() => t.Skip(1).Take(3).Count()));
        Value("bA20-take-skip-first", CallsA20(() => t.Take(4).Skip(2).First()));
        Value("bA20-skip-select-count", CallsA20(() => t.Skip(1).Select(x => x * 2).Count()));
        Value("bA20-skip-select-toarray", CallsA20(() => t.Skip(1).Select(x => x * 2).ToArray().Length));
        Value("bA20-skip-sum", CallsA20(() => t.Skip(1).Sum()));
        Value("bA20-skip-max", CallsA20(() => t.Skip(1).Max()));
        Value("bA20-skip-where-toarray", CallsA20(() => t.Skip(1).Where(x => x > 2).ToArray().Length));
        Value("bA20-skip-aggregate", CallsA20(() => t.Skip(1).Aggregate(0, (a, b) => a * 10 + b)));
        Value("bA20-empty-skip-count", CallsA20(() => e.Skip(1).Count()));
        Value("bA20-empty-take-toarray", CallsA20(() => e.Take(2).ToArray().Length));
        Value("bA20-null-skip", CallsA20(() => ((TracedList<int>)null!).Skip(1).Count()));
    }
}
