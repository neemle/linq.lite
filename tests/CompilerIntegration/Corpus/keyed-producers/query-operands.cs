#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B batch 8: CountBy and AggregateBy whose source or non-lambda argument is itself a query: the source is read through GetEnumerator exactly as the BCL iterator reads it.
internal static partial class Program
{
    [CorpusEntry] static void BatchB8()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14, 9 };
        var la = new List<int>(a);
        string?[] words = { "pear", "fig", "pear", "kiwi" };
        Outcome("b8-countby-where", () => Show(a.Where(x => T("w", x) > 1).CountBy(x => T("k", x % 3)).Select(p => p.Key + "=" + p.Value).ToArray())); Value("b8-countby-where-log", TakeLog());
        Outcome("b8-countby-select-list", () => Show(la.Select(x => T("s", x) * 2).CountBy(x => x % 4).ToArray())); Value("b8-countby-select-list-log", TakeLog());
        Outcome("b8-countby-skip-take", () => Show(a.Skip(1).Take(5).CountBy(x => x % 2).Select(p => p.Key + "=" + p.Value).ToList()));
        Outcome("b8-countby-append-null-key", () => Show(words.Append(null).CountBy(x => x).Select(p => p.Key + "=" + p.Value).ToArray()));
        Outcome("b8-countby-comparer-query", () => Show(words.Where(w => w != null).CountBy(w => w, StringComparer.OrdinalIgnoreCase).Select(p => p.Key + "=" + p.Value).ToArray()));
        Outcome("b8-countby-distinct", () => Show(a.Distinct().CountBy(x => x % 3).Select(p => p.Key + "=" + p.Value).ToArray()));
        Outcome("b8-countby-twice", () => Show(a.CountBy(x => x % 4).Select(p => p.Key).CountBy(k => k % 2).Select(p => p.Key + "=" + p.Value).ToArray()));
        Outcome("b8-countby-empty-query", () => Show(a.Where(x => x > 100).CountBy(x => x).ToArray()));
        Outcome("b8-countby-first", () => Show(a.Where(x => T("w", x) > 1).CountBy(x => T("k", x)).First())); Value("b8-countby-first-log", TakeLog());
        Outcome("b8-aggregateby-where", () => Show(a.Where(x => x > 1).AggregateBy(x => x % 2, 0, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray()));
        Outcome("b8-aggregateby-select-seedselector", () => Show(a.Select(x => x + 1).AggregateBy(x => x % 3, k => k * 100, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray()));
        Outcome("b8-aggregateby-seed-query", () => Show(a.AggregateBy(x => x % 2, a.Where(v => v > 100).Count(), (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray()));
        Outcome("b8-aggregateby-null-key", () => Show(words.Append(null).AggregateBy(x => x, 0, (acc, x) => acc + 1).ToArray()));
        Outcome("b8-countby-null-source-query", () => Show(((int[])null!).Where(x => x > 1).CountBy(x => x).ToArray()));
        Outcome("b8-countby-nested-terminal", () => Show(a.Where(x => x > 1).ToArray().CountBy(x => x % 2).Select(p => p.Key + "=" + p.Value).ToArray()));
        IEnumerable<int> ea = a;
        IEnumerable<int> lazy = a.Where(x => x > 1);
        var hs = new HashSet<int>(a);
        var dict = new Dictionary<int, string> { [1] = "a", [2] = "b", [3] = "c" };
        Outcome("b8-select-count-enumerable", () => Show(ea.Select(x => T("s", x)).Count())); Value("b8-select-count-enumerable-log", TakeLog());
        Outcome("b8-select-count-lazy-source", () => Show(lazy.Select(x => T("s", x)).Count())); Value("b8-select-count-lazy-source-log", TakeLog());
        Outcome("b8-where-select-count-enumerable", () => Show(ea.Where(x => T("w", x) > 1).Select(x => T("s", x)).Count())); Value("b8-where-select-count-enumerable-log", TakeLog());
        Outcome("b8-select-where-count-enumerable", () => Show(ea.Select(x => T("s", x)).Where(x => T("w", x) > 1).Count())); Value("b8-select-where-count-enumerable-log", TakeLog());
        Outcome("b8-select-count-hashset", () => Show(hs.Select(x => T("s", x)).Count())); Value("b8-select-count-hashset-log", TakeLog());
        Outcome("b8-select-count-dictionary-values", () => Show(dict.Values.Select(x => T("s", x.Length)).Count())); Value("b8-select-count-dictionary-values-log", TakeLog());
        Outcome("b8-select-count-traced", () => Show(new TracedSource<int>("t", 1, 2, 3).Select(x => T("s", x)).Count())); Value("b8-select-count-traced-log", TakeLog());
        Outcome("b8-select-count-empty", () => Show(Enumerable.Empty<int>().Select(y => T("s", y)).Count())); Value("b8-select-count-empty-log", TakeLog());
        Outcome("b8-select-count-range", () => Show(Enumerable.Range(0, 4).Select(y => T("s", y)).Count())); Value("b8-select-count-range-log", TakeLog());
        Outcome("b8-select-select-count-enumerable", () => Show(ea.Select(x => T("s1", x)).Select(x => T("s2", x)).Count())); Value("b8-select-select-count-enumerable-log", TakeLog());
        Outcome("b8-select-longcount-enumerable", () => Show(ea.Select(x => T("s", x)).LongCount())); Value("b8-select-longcount-enumerable-log", TakeLog());
        Outcome("b8-select-count-null-enumerable", () => Show(((IEnumerable<int>)null!).Select(x => x).Count()));
        Outcome("b8-select-count-null-selector", () => Show(ea.Select((Func<int, int>)null!).Count()));
    }
}
