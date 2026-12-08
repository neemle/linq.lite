#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B second pass (LINQ-99): sort paths. OrderBy/ThenBy/Order over int keys: the counting sort for a narrow key range, the exact-size result array, the source read without a copy, all against the BCL's stable order.
internal static partial class Program
{
    private sealed record RowB9(int Key, int Id);

    [CorpusEntry] static void BatchB9()
    {
        var wide = new int[200]; for (var i = 0; i < wide.Length; i++) wide[i] = (i * 7919) % 1000 - 300;
        var narrow = new int[300]; for (var i = 0; i < narrow.Length; i++) narrow[i] = (i * 31) % 97;
        var tiny = new int[] { 5, 3, 9, 3, 1, 5 };
        var sparse = new int[100]; for (var i = 0; i < sparse.Length; i++) sparse[i] = i % 2 == 0 ? int.MinValue + i : int.MaxValue - i;
        var rows = new RowB9[120]; for (var i = 0; i < rows.Length; i++) rows[i] = new RowB9((i * 13) % 11, i);
        var empty = new int[0];
        int[]? nullArray = null;
        var lnarrow = new List<int>(narrow);
        var captured = 7;
        Outcome("b9-orderby-narrow", () => Show(narrow.OrderBy(x => x % 97).ToArray()));
        Outcome("b9-orderby-narrow-identity", () => Show(narrow.OrderBy(x => x).ToArray()));
        Outcome("b9-orderby-narrow-desc", () => Show(narrow.OrderByDescending(x => x % 50).ToArray()));
        Outcome("b9-orderby-narrow-tolist", () => Show(narrow.OrderBy(x => x % 13).ToList()));
        Outcome("b9-orderby-captured", () => Show(narrow.OrderBy(x => (x + captured) % 41).ToArray()));
        Outcome("b9-orderby-negative-keys", () => Show(narrow.OrderBy(x => -x).ToArray()));
        Outcome("b9-orderby-wide-range", () => Show(wide.OrderBy(x => x).ToArray()));
        Outcome("b9-orderby-wide-desc", () => Show(wide.OrderByDescending(x => x * 3).ToArray()));
        Outcome("b9-orderby-extreme-keys", () => Show(sparse.OrderBy(x => x).ToArray()));
        Outcome("b9-orderby-extreme-keys-desc", () => Show(sparse.OrderByDescending(x => x).ToList()));
        Outcome("b9-orderby-tiny", () => Show(tiny.OrderBy(x => x).ToArray()));
        Outcome("b9-orderby-empty", () => Show(empty.OrderBy(x => x).ToArray()));
        Outcome("b9-orderby-empty-same-instance", () => Show(ReferenceEquals(empty.OrderBy(x => x).ToArray(), empty.OrderBy(x => x).ToArray())));
        Outcome("b9-orderby-single", () => Show(new[] { 4 }.OrderBy(x => x).ToArray()));
        Outcome("b9-orderby-stability", () => Show(rows.OrderBy(r => r.Key).Select(r => r.Id).ToArray()));
        Outcome("b9-orderby-stability-toarray", () => Show(string.Join(",", rows.OrderBy(r => r.Key).ToArray().Select(r => r.Id))));
        Outcome("b9-orderby-stability-desc", () => Show(string.Join(",", rows.OrderByDescending(r => r.Key).ToArray().Select(r => r.Id))));
        Outcome("b9-thenby-narrow", () => Show(rows.OrderBy(r => r.Key).ThenByDescending(r => r.Id % 7).ToArray().Select(r => r.Id).ToArray()));
        Outcome("b9-order-narrow", () => Show(narrow.Order().ToArray()));
        Outcome("b9-order-desc", () => Show(narrow.OrderDescending().ToList()));
        Outcome("b9-orderby-list-source", () => Show(lnarrow.OrderBy(x => x % 17).ToArray()));
        Outcome("b9-orderby-null-source", () => Show(nullArray!.OrderBy(x => x).ToArray()));
        Outcome("b9-orderby-null-selector", () => Show(narrow.OrderBy((Func<int, int>)null!).ToArray()));
        Outcome("b9-orderby-throwing-selector", () => Show(narrow.OrderBy(x => x == 40 ? throw new InvalidOperationException("k40") : x).ToArray()));
        // A key selector that changes the source: the BCL sorts a copy, so the result holds the values from before the change.
        var mutated = new int[] { 9, 4, 7, 1, 8, 2, 6, 3, 5, 0, 12, 11, 10, 15, 14, 13, 19, 18, 17, 16, 24, 23, 22, 21, 20, 29, 28, 27, 26, 25, 34, 33, 32, 31, 30 };
        Outcome("b9-orderby-selector-mutates-source", () => { var r = mutated.OrderBy(x => { mutated[0] = 100; return x; }).ToArray(); return Show(r) + "/" + mutated[0]; });
        var after = new int[] { 3, 1, 2 };
        Outcome("b9-orderby-result-is-new-array", () => { var r = after.OrderBy(x => x).ToArray(); after[0] = 50; return Show(r) + "/" + ReferenceEquals(r, after); });
        Outcome("b9-orderby-where-before", () => Show(narrow.Where(x => x > 10).OrderBy(x => x % 9).ToArray()));
        Outcome("b9-orderby-select-after", () => Show(narrow.OrderBy(x => x % 9).Select(x => x + 1).ToArray()));
        Outcome("b9-orderby-take-after", () => Show(narrow.OrderBy(x => x % 9).Take(5).ToArray()));
        Outcome("b9-orderby-short-keys", () => Show(narrow.Select(x => (short)(x % 60)).OrderBy(x => x).ToArray()));
        Outcome("b9-orderby-char-keys", () => Show("the quick brown fox jumps over the lazy dog and keeps running far away".OrderBy(c => c).ToArray()));
        Outcome("b9-orderby-uint-keys", () => Show(narrow.Select(x => (uint)x).OrderBy(x => x % 31u).ToArray()));
    }
}
