#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B second pass (LINQ-99): Sum, Min, Max, Average, Count and the other consuming terminals after Union, Intersect and Except over int arrays, with the bitmap set behind them.
internal static partial class Program
{
    private static int SetAtB14(int[] array, int index, int value, int result) { array[index] = value; return result; }

    [CorpusEntry] static void BatchB14()
    {
        var a = new int[600]; for (var i = 0; i < a.Length; i++) a[i] = (i * 7919) % 1000;
        var b = new int[300]; for (var i = 0; i < b.Length; i++) b[i] = (i * 31) % 1000;
        var small = new[] { 4, 1, 3, 1, 2, 4, 14, 9 };
        var small2 = new[] { 4, 2, 7, 9, 9 };
        var wideA = new[] { 1, 1_000_000, -1_000_000, 5, 1_000_000_000, 7 };
        var wideB = new[] { 5, 1_000_000_000, 99, -1_000_000 };
        var empty = new int[0];
        int[]? nullArray = null;
        var live = new[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        var liveSecond = new[] { 20, 30 };
        Outcome("b14-union-sum", () => Show(a.Union(b).Sum()));
        Outcome("b14-union-sum-small", () => Show(small.Union(small2).Sum()));
        Outcome("b14-union-min", () => Show(a.Union(b).Min()));
        Outcome("b14-union-max", () => Show(a.Union(b).Max()));
        Outcome("b14-union-average", () => Show(a.Union(b).Average()));
        Outcome("b14-union-count", () => Show(a.Union(b).Count()));
        Outcome("b14-union-longcount", () => Show(a.Union(b).LongCount()));
        Outcome("b14-union-any", () => Show(a.Union(b).Any()));
        Outcome("b14-union-first", () => Show(a.Union(b).First()));
        Outcome("b14-union-last", () => Show(a.Union(b).Last()));
        Outcome("b14-union-elementat", () => Show(a.Union(b).ElementAt(5)));
        Outcome("b14-union-contains", () => Show(a.Union(b).Contains(999)));
        Outcome("b14-union-aggregate", () => Show(small.Union(small2).Aggregate(0, (s, x) => s * 3 + x)));
        Outcome("b14-union-sum-selector", () => Show(a.Union(b).Sum(x => x * 2)));
        Outcome("b14-union-where-sum", () => Show(a.Union(b).Where(x => x % 2 == 0).Sum()));
        Outcome("b14-union-select-max", () => Show(a.Union(b).Select(x => x % 37).Max()));
        Outcome("b14-union-count-pred", () => Show(a.Union(b).Count(x => x > 500)));
        Outcome("b14-union-wide-sum", () => Show(wideA.Union(wideB).Select(x => (long)x).Sum()));
        Outcome("b14-union-wide-min", () => Show(wideA.Union(wideB).Min()));
        Outcome("b14-union-empty-first", () => Show(empty.Union(small2).Sum()));
        Outcome("b14-union-empty-second", () => Show(small.Union(empty).Max()));
        Outcome("b14-union-both-empty-count", () => Show(empty.Union(empty).Count()));
        Outcome("b14-union-both-empty-sum", () => Show(empty.Union(empty).Sum()));
        Outcome("b14-union-both-empty-min", () => Show(empty.Union(empty).Min()));
        Outcome("b14-union-null-first", () => Show(nullArray!.Union(small).Sum()));
        Outcome("b14-union-null-second", () => Show(small.Union(nullArray!).Sum()));
        Outcome("b14-union-sum-overflow", () => Show(new[] { int.MaxValue, 1, 2 }.Union(new[] { 5, int.MaxValue }).Sum()));
        Outcome("b14-union-first-changes", () => Show(live.Union(liveSecond).Select(x => SetAtB14(live, 6, -4_000_000, x)).Sum()));
        Outcome("b14-intersect-sum", () => Show(a.Intersect(b).Sum()));
        Outcome("b14-intersect-min", () => Show(a.Intersect(b).Min()));
        Outcome("b14-intersect-average", () => Show(a.Intersect(b).Average()));
        Outcome("b14-except-sum", () => Show(a.Except(b).Sum()));
        Outcome("b14-except-max", () => Show(a.Except(b).Max()));
        Outcome("b14-except-average", () => Show(a.Except(b).Average()));
        Outcome("b14-except-wide-sum", () => Show(wideA.Except(wideB).Select(x => (long)x).Sum()));
        Outcome("b14-intersect-empty-max", () => Show(small.Intersect(empty).Max()));
        Outcome("b14-except-all-removed-min", () => Show(small2.Except(small2).Min()));
        Outcome("b14-distinct-sum", () => Show(a.Distinct().Sum()));
        Outcome("b14-distinct-max", () => Show(a.Distinct().Max()));
    }
}
