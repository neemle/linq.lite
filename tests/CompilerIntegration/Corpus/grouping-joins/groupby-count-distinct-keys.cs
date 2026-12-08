#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B second pass (LINQ-99): GroupBy(key).Count() and GroupBy(key).Select(g => g.Key).ToArray() over an int array with a pure int key count the distinct keys in a bitmap over the range of the keys (a HashSet<int> when the range is wide).
internal static partial class Program
{
    [CorpusEntry] static void BatchB17()
    {
        var a = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35 };
        var empty = new int[0];
        var one = new[] { 7 };
        var negative = new[] { -5, 5, -4, 4, -5, 5, -1000, 1000, 0 };
        var wide = new[] { int.MinValue, int.MaxValue, 0, int.MinValue, 5, int.MaxValue, 1 };
        var same = new[] { 3, 3, 3, 3 };
        var list = new List<int> { 1, 2, 3, 1, 2 };
        int[]? nullArray = null;
        var mod = 4; var shift = 100;
        Outcome("b17-count", () => Show(a.GroupBy(x => x % 4).Count()));
        Outcome("b17-count-empty", () => Show(empty.GroupBy(x => x % 4).Count()));
        Outcome("b17-count-one", () => Show(one.GroupBy(x => x % 4).Count()));
        Outcome("b17-count-same", () => Show(same.GroupBy(x => x).Count()));
        Outcome("b17-count-negative", () => Show(negative.GroupBy(x => x % 6).Count()));
        Outcome("b17-count-negative-identity", () => Show(negative.GroupBy(x => x).Count()));
        Outcome("b17-count-wide", () => Show(wide.GroupBy(x => x).Count()));
        Outcome("b17-count-wide-shifted", () => Show(wide.GroupBy(x => x + 7).Count()));
        Outcome("b17-count-captured", () => Show(a.GroupBy(x => x % mod + shift).Count()));
        Outcome("b17-count-overflow-key", () => Show(wide.GroupBy(x => x * 2).Count()));
        Outcome("b17-count-null-source", () => Show(nullArray!.GroupBy(x => x % 4).Count()));
        Outcome("b17-count-list", () => Show(list.GroupBy(x => x % 2).Count()));
        Outcome("b17-count-impure", () => { var log = new List<int>(); var r = a.GroupBy(x => { log.Add(x); return x % 4; }).Count(); return Show(r + ":" + log.Count + ":" + string.Join(",", log.Take(5))); });
        Outcome("b17-count-key-throws", () => Show(a.GroupBy(x => x == 3 ? throw new InvalidOperationException("three") : x % 4).Count()));
        Outcome("b17-count-key-divide", () => Show(a.GroupBy(x => 100 / (x - 3)).Count()));
        Outcome("b17-select-key", () => Show(a.GroupBy(x => x % 4).Select(g => g.Key).ToArray()));
        Outcome("b17-select-key-order", () => Show(negative.GroupBy(x => x % 6).Select(g => g.Key).ToArray()));
        Outcome("b17-select-key-empty", () => Show(empty.GroupBy(x => x % 4).Select(g => g.Key).ToArray()));
        Outcome("b17-select-key-one", () => Show(one.GroupBy(x => x).Select(g => g.Key).ToArray()));
        Outcome("b17-select-key-wide", () => Show(wide.GroupBy(x => x).Select(g => g.Key).ToArray()));
        Outcome("b17-select-key-wide-shifted", () => Show(wide.GroupBy(x => x - 3).Select(g => g.Key).ToArray()));
        Outcome("b17-select-key-captured", () => Show(a.GroupBy(x => x % mod + shift).Select(g => g.Key).ToArray()));
        Outcome("b17-select-key-null-source", () => Show(nullArray!.GroupBy(x => x % 4).Select(g => g.Key).ToArray()));
        Outcome("b17-select-key-list", () => Show(list.GroupBy(x => x % 2).Select(g => g.Key).ToArray()));
        Outcome("b17-select-key-impure", () => { var log = new List<int>(); var r = a.GroupBy(x => { log.Add(x); return x % 4; }).Select(g => g.Key).ToArray(); return Show(string.Join(",", r) + ":" + log.Count); });
        Outcome("b17-select-key-length", () => Show(a.GroupBy(x => x % 5).Select(g => g.Key).ToArray().Length));
    }
}
