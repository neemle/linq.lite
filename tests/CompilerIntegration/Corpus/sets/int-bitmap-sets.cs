#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B second pass (LINQ-99): Union, Intersect and Except over int arrays: the set behind them is a bitmap when the keys are close together; results, order, duplicates and the array changing while the query runs must be the BCL's.
internal static partial class Program
{
    private static int SetAtB10(int[] array, int index, int value, int result) { array[index] = value; return result; }
    private static int GrowB10(List<int> list, int result) { list.Add(4); return result; }

    [CorpusEntry] static void BatchB10()
    {
        var a = new int[600]; for (var i = 0; i < a.Length; i++) a[i] = (i * 7919) % 1000;
        var b = new int[300]; for (var i = 0; i < b.Length; i++) b[i] = (i * 31) % 1000;
        var small = new[] { 4, 1, 3, 1, 2, 4, 14, 9 };
        var small2 = new[] { 4, 2, 7, 9, 9 };
        var extremeA = new[] { int.MinValue, 0, int.MaxValue, 5, int.MinValue, 7 };
        var extremeB = new[] { int.MaxValue, 7, int.MinValue + 1 };
        var wideA = new[] { 1, 1_000_000, -1_000_000, 5, 1_000_000_000, 7 };
        var wideB = new[] { 5, 1_000_000_000, 99, -1_000_000 };
        var lb = new List<int>(b);
        IEnumerable<int> eb = b;
        var empty = new int[0];
        int[]? nullArray = null;
        Outcome("b10-intersect-large", () => Show(a.Intersect(b).ToArray()));
        Outcome("b10-intersect-count", () => Show(a.Intersect(b).Count()));
        Outcome("b10-intersect-tolist", () => Show(a.Intersect(lb).ToList()));
        Outcome("b10-intersect-small", () => Show(small.Intersect(small2).ToArray()));
        Outcome("b10-intersect-enumerable-second", () => Show(a.Intersect(eb).ToArray()));
        Outcome("b10-intersect-traced-second", () => Show(small.Intersect(new TracedSource<int>("t", 4, 9, 9, 100)).ToArray())); Value("b10-intersect-traced-second-log", TakeLog());
        Outcome("b10-intersect-wide", () => Show(wideA.Intersect(wideB).ToArray()));
        Outcome("b10-intersect-extreme", () => Show(extremeA.Intersect(extremeB).ToArray()));
        Outcome("b10-intersect-empty-second", () => Show(small.Intersect(empty).ToArray()));
        Outcome("b10-intersect-empty-first", () => Show(empty.Intersect(small).ToArray()));
        Outcome("b10-intersect-first", () => Show(a.Intersect(b).First()));
        Outcome("b10-intersect-sum", () => Show(a.Intersect(b).Sum()));
        Outcome("b10-intersect-where-before", () => Show(a.Where(x => x % 2 == 0).Intersect(b).ToArray()));
        Outcome("b10-intersect-select-after", () => Show(a.Intersect(b).Select(x => x + 1).ToArray()));
        Outcome("b10-except-large", () => Show(a.Except(b).ToArray()));
        Outcome("b10-except-count", () => Show(a.Except(b).Count()));
        Outcome("b10-except-list-second", () => Show(a.Except(lb).ToList()));
        Outcome("b10-except-small", () => Show(small.Except(small2).ToArray()));
        Outcome("b10-except-enumerable-second", () => Show(a.Except(eb).ToArray()));
        Outcome("b10-except-wide", () => Show(wideA.Except(wideB).ToArray()));
        Outcome("b10-except-extreme", () => Show(extremeA.Except(extremeB).ToArray()));
        Outcome("b10-except-empty-second", () => Show(small.Except(empty).ToArray()));
        Outcome("b10-except-empty-first", () => Show(empty.Except(small).ToArray()));
        Outcome("b10-except-any", () => Show(small.Except(small2).Any()));
        Outcome("b10-except-last", () => Show(a.Except(b).Last()));
        Outcome("b10-union-large", () => Show(a.Union(b).ToArray()));
        Outcome("b10-union-count", () => Show(a.Union(b).Count()));
        Outcome("b10-union-tolist", () => Show(a.Union(b).ToList()));
        Outcome("b10-union-small", () => Show(small.Union(small2).ToArray()));
        Outcome("b10-union-wide", () => Show(wideA.Union(wideB).ToArray()));
        Outcome("b10-union-extreme", () => Show(extremeA.Union(extremeB).ToArray()));
        Outcome("b10-union-empty-second", () => Show(small.Union(empty).ToArray()));
        Outcome("b10-union-empty-first", () => Show(empty.Union(small2).ToArray()));
        Outcome("b10-union-both-empty", () => Show(empty.Union(empty).ToArray()));
        Outcome("b10-union-sum", () => Show(a.Union(b).Sum()));
        Outcome("b10-union-first", () => Show(small.Union(small2).First()));
        Outcome("b10-union-select-after", () => Show(small.Union(small2).Select(x => x * 2).ToArray()));
        Outcome("b10-union-null-first", () => Show(nullArray!.Union(small).ToArray()));
        Outcome("b10-union-null-second", () => Show(small.Union(nullArray!).ToArray()));
        Outcome("b10-intersect-null-second", () => Show(small.Intersect(null!).ToArray()));
        Outcome("b10-except-null-first", () => Show(nullArray!.Except(small).ToArray()));
        var dups = new int[400]; for (var i = 0; i < dups.Length; i++) dups[i] = (i * 37) % 123 - 40;
        var liveD = new[] { 1, 2, 2, 3, 4, 5, 6, 7, 8, 8 };
        Outcome("b10-distinct-large", () => Show(a.Distinct().ToArray()));
        Outcome("b10-distinct-dups", () => Show(dups.Distinct().ToArray()));
        Outcome("b10-distinct-count", () => Show(dups.Distinct().Count()));
        Outcome("b10-distinct-tolist", () => Show(dups.Distinct().ToList()));
        Outcome("b10-distinct-small", () => Show(small.Distinct().ToArray()));
        Outcome("b10-distinct-wide", () => Show(wideA.Distinct().ToArray()));
        Outcome("b10-distinct-extreme", () => Show(extremeA.Distinct().ToArray()));
        Outcome("b10-distinct-empty", () => Show(empty.Distinct().ToArray()));
        Outcome("b10-distinct-empty-same-instance", () => Show(ReferenceEquals(empty.Distinct().ToArray(), empty.Distinct().ToArray())));
        Outcome("b10-distinct-first", () => Show(dups.Distinct().First()));
        Outcome("b10-distinct-any", () => Show(dups.Distinct().Any()));
        Outcome("b10-distinct-sum", () => Show(dups.Distinct().Sum()));
        Outcome("b10-distinct-select-after", () => Show(small.Distinct().Select(x => x * 2).ToArray()));
        Outcome("b10-distinct-where-after", () => Show(dups.Distinct().Where(x => x > 0).ToArray()));
        Outcome("b10-distinct-null-source", () => Show(nullArray!.Distinct().ToArray()));
        Outcome("b10-distinct-source-changes", () => Show(liveD.Distinct().Select(x => SetAtB10(liveD, 9, 700_000, x)).ToArray()));
        // The first array changes while the query is read: a key outside the range of the bitmap shows up (the BCL's set takes any key).
        var sec1 = new[] { 2, 4 }; var sec2 = new[] { 2 }; var sec3 = new[] { 20, 30 };
        var live = new[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        Outcome("b10-except-first-changes", () => Show(live.Except(sec1).Select(x => SetAtB10(live, 6, 1_000_000, x)).ToArray()));
        var live2 = new[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        Outcome("b10-except-first-changes-twice", () => Show(live2.Except(sec2).Select(x => SetAtB10(live2, 6, 900_000, SetAtB10(live2, 7, 900_000, x))).ToArray()));
        var live3 = new[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        Outcome("b10-union-first-changes", () => Show(live3.Union(sec3).Select(x => SetAtB10(live3, 6, -5_000_000, x)).ToArray()));
        // The second list changes after the set was built: it is read once.
        var growing = new List<int> { 1, 2, 3 };
        Outcome("b10-intersect-second-list-grows", () => Show(small.Intersect(growing).Select(x => GrowB10(growing, x)).ToArray()));
    }
}
