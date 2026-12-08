#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 25: Except, Intersect, ExceptBy and IntersectBy with a Take, TakeLast, TakeWhile or ElementAt after them. The iterators read their second sequence on the first MoveNext, so a Take or TakeLast of zero or
// less (which answers an empty array without enumerating) and an ElementAt with a negative index never read it, and a Take before the stage does not stop it from being read. A traced second sequence shows when it is read.
// Baseline against Soft is the only claim.
internal static partial class Program
{
    static string CallsA25(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }
    static string Join25(IEnumerable<int> items) => string.Join(",", items);
    static int KeyA25(int x) { FamilyLog.Log.Add("k" + x); return x % 4; }

    [CorpusEntry] static void BatchA25()
    {
        int[] a = { 3, 1, 2, 4, 5, 6 };
        var second = new TracedSource<int>("second", 2, 4, 9);
        var secondKeys = new TracedSource<int>("secondKeys", 2, 3);
        Value("bA25-except-take", CallsA25(() => Join25(a.Except(second).Take(2).ToArray())));
        Value("bA25-except-take0", CallsA25(() => Join25(a.Except(second).Take(0).ToArray())));
        Value("bA25-except-take-negative-count", CallsA25(() => a.Except(second).Take(-3).Count()));
        Value("bA25-except-take0-first", CallsA25(() => a.Except(second).Take(0).FirstOrDefault()));
        Value("bA25-except-takelast", CallsA25(() => Join25(a.Except(second).TakeLast(2).ToArray())));
        Value("bA25-except-takelast0", CallsA25(() => Join25(a.Except(second).TakeLast(0).ToList())));
        Value("bA25-except-takewhile", CallsA25(() => Join25(a.Except(second).TakeWhile(x => x > 0).ToArray())));
        Value("bA25-except-elementat", CallsA25(() => a.Except(second).ElementAt(2)));
        Value("bA25-except-elementat-negative", CallsA25(() => a.Except(second).ElementAt(-1)));
        Value("bA25-except-elementatordefault-negative", CallsA25(() => a.Except(second).ElementAtOrDefault(-1)));
        Value("bA25-except-elementat-out", CallsA25(() => a.Except(second).ElementAt(40)));
        Value("bA25-intersect-take", CallsA25(() => Join25(a.Intersect(second).Take(1).ToArray())));
        Value("bA25-intersect-take0", CallsA25(() => Join25(a.Intersect(second).Take(0).ToArray())));
        Value("bA25-intersect-elementat", CallsA25(() => a.Intersect(second).ElementAt(1)));
        Value("bA25-intersect-elementat-negative", CallsA25(() => a.Intersect(second).ElementAt(-2)));
        Value("bA25-intersect-elementatordefault", CallsA25(() => a.Intersect(second).ElementAtOrDefault(9)));
        Value("bA25-take0-before-intersect", CallsA25(() => Join25(a.Take(0).Intersect(second).ToArray())));
        Value("bA25-take0-before-except", CallsA25(() => Join25(a.Take(0).Except(second).ToArray())));
        Value("bA25-take-before-except-take0-after", CallsA25(() => Join25(a.Take(3).Except(second).Take(0).ToArray())));
        Value("bA25-exceptby-take", CallsA25(() => Join25(a.ExceptBy(secondKeys, x => KeyA25(x)).Take(2).ToArray())));
        Value("bA25-exceptby-take0", CallsA25(() => Join25(a.ExceptBy(secondKeys, x => KeyA25(x)).Take(0).ToArray())));
        Value("bA25-exceptby-elementat", CallsA25(() => a.ExceptBy(secondKeys, x => KeyA25(x)).ElementAt(1)));
        Value("bA25-exceptby-elementat-negative", CallsA25(() => a.ExceptBy(secondKeys, x => KeyA25(x)).ElementAt(-1)));
        Value("bA25-intersectby-take", CallsA25(() => Join25(a.IntersectBy(secondKeys, x => KeyA25(x)).Take(2).ToArray())));
        Value("bA25-intersectby-take0", CallsA25(() => Join25(a.IntersectBy(secondKeys, x => KeyA25(x)).Take(0).ToArray())));
        Value("bA25-intersectby-elementatordefault", CallsA25(() => a.IntersectBy(secondKeys, x => KeyA25(x)).ElementAtOrDefault(1)));
        Value("bA25-intersectby-takelast0", CallsA25(() => Join25(a.IntersectBy(secondKeys, x => KeyA25(x)).TakeLast(0).ToArray())));
        var other = new TracedSource<int>("other", 1, 5);
        Value("bA25-two-sets-take0-between", CallsA25(() => Join25(a.Except(second).Take(0).Intersect(other).ToArray())));
        Value("bA25-two-sets-take0-after", CallsA25(() => Join25(a.Except(second).Intersect(other).Take(0).ToArray())));
        Value("bA25-two-sets-take", CallsA25(() => Join25(a.Except(second).Intersect(other).Take(1).ToArray())));
        Value("bA25-two-sets-elementat", CallsA25(() => a.Except(second).Intersect(other).ElementAt(0)));
    }
}
