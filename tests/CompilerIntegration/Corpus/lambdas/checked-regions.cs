#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C7 (stream C): queries inside checked and unchecked regions. The lambdas of a rewritten query move into a helper that is outside the region, so the inlined local function carries the region's arithmetic.
// Every row prints the result (or the exception) and the log of every traced lambda; the differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC7()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] big = { 1, int.MaxValue, 7, int.MaxValue / 2 + 1 };
        string?[] words = { "b", "a", "b", "c", "a", "b" };
        var people = new[] { new { Name = "ann", Age = 30 }, new { Name = "bob", Age = 25 }, new { Name = "cy", Age = 30 } };
        Outcome("c7-checked-select-overflow", () => Show(checked(big.Select(x => T("s", x * 2)).ToArray()))); Value("c7-checked-select-overflow-log", TakeLog());
        Outcome("c7-checked-select-fine", () => Show(checked(a.Select(x => T("s", x * 2)).ToArray()))); Value("c7-checked-select-fine-log", TakeLog());
        Outcome("c7-unchecked-select-overflow", () => Show(unchecked(big.Select(x => T("s", x * 2)).ToArray()))); Value("c7-unchecked-select-overflow-log", TakeLog());
        Outcome("c7-checked-where-count", () => Show(checked(big.Where(x => x * 2 > 0).Count()))); Value("c7-checked-where-count-log", TakeLog());
        Outcome("c7-checked-block-lambda", () => Show(checked(big.Select(x => { var y = x * 2; return y; }).ToArray()))); Value("c7-checked-block-lambda-log", TakeLog());
        Outcome("c7-checked-sum-selector", () => Show(checked(big.Sum(x => x * 2)))); Value("c7-checked-sum-selector-log", TakeLog());
        Outcome("c7-checked-first-pred", () => Show(checked(big.First(x => x * 2 < 0)))); Value("c7-checked-first-pred-log", TakeLog());
        Outcome("c7-checked-groupby-key", () => Show(checked(big.GroupBy(x => x * 2).Count()))); Value("c7-checked-groupby-key-log", TakeLog());
        Outcome("c7-checked-orderby-key", () => Show(checked(big.OrderBy(x => x * 2).ToArray()))); Value("c7-checked-orderby-key-log", TakeLog());
        Outcome("c7-checked-countby", () => Show(checked(big.CountBy(x => x * 2).ToArray()))); Value("c7-checked-countby-log", TakeLog());
        Outcome("c7-checked-countby-fine", () => Show(checked(a.CountBy(x => x * 2).ToArray()))); Value("c7-checked-countby-fine-log", TakeLog());
        Outcome("c7-checked-aggregateby", () => Show(checked(big.AggregateBy(x => x % 2, 0, (acc, x) => acc + x * 2).ToArray()))); Value("c7-checked-aggregateby-log", TakeLog());
        Outcome("c7-checked-aggregate", () => Show(checked(big.Aggregate(0, (acc, x) => acc + x)))); Value("c7-checked-aggregate-log", TakeLog());
        Outcome("c7-checked-nested-unchecked", () => Show(checked(big.Select(x => unchecked(x * 2)).ToArray()))); Value("c7-checked-nested-unchecked-log", TakeLog());
        Outcome("c7-unchecked-nested-checked", () => Show(unchecked(big.Select(x => checked(x * 2)).ToArray()))); Value("c7-unchecked-nested-checked-log", TakeLog());
        Outcome("c7-checked-statement", () => { checked { return Show(big.Select(x => x + 1).ToArray()); } });
        Outcome("c7-unchecked-statement", () => { unchecked { return Show(big.Select(x => x + 1).ToArray()); } });
        Outcome("c7-checked-captured", () => { int k = 3; checked { return Show(big.Select(x => x * k).ToArray()); } });
        Outcome("c7-checked-long-select", () => Show(checked(a.Select(x => (long)x * long.MaxValue).ToArray()))); Value("c7-checked-long-select-log", TakeLog());
        Outcome("c7-checked-index-lambda", () => Show(checked(big.Select((x, i) => x + i).ToArray()))); Value("c7-checked-index-lambda-log", TakeLog());
        Outcome("c7-checked-takewhile", () => Show(checked(big.TakeWhile(x => x * 2 > 0).ToArray()))); Value("c7-checked-takewhile-log", TakeLog());
        Outcome("c7-checked-selectmany", () => Show(checked(big.SelectMany(x => new[] { x * 2 }).ToArray()))); Value("c7-checked-selectmany-log", TakeLog());
        Outcome("c7-countby-generic", () => Show(CountByGeneric(a, x => T("k", x % 3)))); Value("c7-countby-generic-log", TakeLog());
        Outcome("c7-countby-generic-string", () => Show(CountByGeneric(words, x => x))); Value("c7-countby-generic-string-log", TakeLog());
        Outcome("c7-aggregateby-generic", () => Show(AggregateByGeneric(a, x => x % 3, x => T("sel", x)))); Value("c7-aggregateby-generic-log", TakeLog());
        Outcome("c7-countby-anon-key", () => Show(a.CountBy(x => new { M = x % 3, N = x % 2 }).Select(p => p.Key.M + "," + p.Key.N + "=" + p.Value).ToArray())); Value("c7-countby-anon-key-log", TakeLog());
        Outcome("c7-countby-anon-source", () => Show(people.CountBy(p => p.Age).Select(q => q.Key + "=" + q.Value).ToArray())); Value("c7-countby-anon-source-log", TakeLog());
        Outcome("c7-aggregateby-anon-source", () => Show(people.AggregateBy(p => p.Age, 0, (acc, p) => acc + p.Name.Length).Select(q => q.Key + "=" + q.Value).ToArray())); Value("c7-aggregateby-anon-source-log", TakeLog());
        Outcome("c7-aggregateby-anon-key", () => Show(a.AggregateBy(x => new { M = x % 2 }, 0L, (acc, x) => acc + x).Select(q => q.Key.M + "=" + q.Value).ToArray())); Value("c7-aggregateby-anon-key-log", TakeLog());
        Outcome("c7-countby-anon-key-count", () => Show(a.CountBy(x => new { M = x % 3 }).Count())); Value("c7-countby-anon-key-count-log", TakeLog());
    }

    static string CountByGeneric<TItem, TKey>(IEnumerable<TItem> items, Func<TItem, TKey> key) where TKey : notnull => string.Join(";", items.CountBy(key).Select(p => p.Key + "=" + p.Value).ToArray());
    static string AggregateByGeneric<TItem, TKey>(IEnumerable<TItem> items, Func<TItem, TKey> key, Func<TItem, int> value) where TKey : notnull => string.Join(";", items.AggregateBy(key, 0, (acc, x) => acc + value(x)).Select(p => p.Key + "=" + p.Value).ToArray());
}
