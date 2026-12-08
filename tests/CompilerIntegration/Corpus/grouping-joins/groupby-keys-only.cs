#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B second pass (LINQ-99): GroupBy(key).Select(g => g.Key).ToArray(): only the keys in the order the groups appear.
internal static partial class Program
{
    [CorpusEntry] static void BatchB12()
    {
        var data = new int[500]; for (var i = 0; i < data.Length; i++) data[i] = (i * 7919) % 1000;
        var small = new[] { 4, 1, 3, 1, 2, 4, 14, 9, 3 };
        var words = new[] { "pear", "fig", "pear", "kiwi", "fig", "plum", "apple" };
        string?[] maybe = { "a", null, "b", null, "a" };
        var longs = new long[] { 5, 1L << 40, 5, -3, 1L << 40 };
        var empty = new int[0];
        int[]? nullArray = null;
        var ls = new List<int>(small);
        IEnumerable<int> es = small;
        Outcome("b12-groupby-key-toarray", () => Show(data.GroupBy(x => x % 97).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-small", () => Show(small.GroupBy(x => x).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-paren-lambda", () => Show(small.GroupBy(x => x % 3).Select((g) => g.Key).ToArray()));
        Outcome("b12-groupby-key-list", () => Show(ls.GroupBy(x => x % 4).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-enumerable", () => Show(es.GroupBy(x => x % 4).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-strings", () => Show(words.GroupBy(w => w).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-string-length", () => Show(words.GroupBy(w => w.Length).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-null-strings", () => Show(maybe.GroupBy(w => w).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-longs", () => Show(longs.GroupBy(x => x).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-bool", () => Show(small.GroupBy(x => x > 3).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-char", () => Show(words.GroupBy(w => w[0]).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-empty", () => Show(empty.GroupBy(x => x).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-empty-same-instance", () => Show(ReferenceEquals(empty.GroupBy(x => x).Select(g => g.Key).ToArray(), empty.GroupBy(x => x).Select(g => g.Key).ToArray())));
        Outcome("b12-groupby-key-null-source", () => Show(nullArray!.GroupBy(x => x).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-null-selector", () => Show(small.GroupBy((Func<int, int>)null!).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-selector-throws", () => Show(small.GroupBy(x => x == 14 ? throw new InvalidOperationException("k14") : x).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-traced", () => Show(small.GroupBy(x => T("k", x % 3)).Select(g => g.Key).ToArray())); Value("b12-groupby-key-traced-log", TakeLog());
        Outcome("b12-groupby-key-traced-source", () => Show(new TracedSource<int>("t", 3, 1, 3, 2).GroupBy(x => x % 2).Select(g => g.Key).ToArray())); Value("b12-groupby-key-traced-source-log", TakeLog());
        Outcome("b12-groupby-key-negative", () => Show(small.GroupBy(x => -x).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-other-select", () => Show(small.GroupBy(x => x % 3).Select(g => g.Key * 2).ToArray()));
        Outcome("b12-groupby-key-tolist", () => Show(small.GroupBy(x => x % 3).Select(g => g.Key).ToList()));
        Outcome("b12-groupby-key-count", () => Show(small.GroupBy(x => x % 3).Select(g => g.Key).Count()));
        Outcome("b12-groupby-key-where-before", () => Show(small.Where(x => x > 1).GroupBy(x => x % 3).Select(g => g.Key).ToArray()));
        Outcome("b12-groupby-key-after-where", () => Show(small.GroupBy(x => x % 3).Select(g => g.Key).Where(k => k > 0).ToArray()));
    }
}
