#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 29: CountBy and AggregateBy as a deferred producer that reproduces the BCL iterator. Every row prints what System.Linq computes; the differential (Baseline against Soft) is the only claim.
// The rows cover what the iterator does that a plain loop would not: arguments checked when the call is made (and not when the result is enumerated), nothing run before the first MoveNext, the source
// enumerator held open until the result enumeration ends or is disposed (a traced source logs it), an empty array answered without enumerating, the dictionary's own order, null keys, a comparer, the
// checked accumulator, the seed selector called only for a new key, the key selector run once per element in order, every enumeration of the result starting over, and the chains after it.
// Shuffle rows compare the multiset, the count, the calls and the exceptions, never the order (it is random by design).
internal static partial class Program
{
    static int Key29(int x) => x % 3;
    static int Bias29;

    [CorpusEntry] static void Batch29()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        var list = new List<int>(a);
        string?[] words = { "b", "B", "a", "bb", "a", "A" };
        int mod = 3;
        // CountBy over the common sources.
        Line("b29-countby-array", a.CountBy(x => x % 3).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-list", list.CountBy(x => x % 3).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-captured", a.CountBy(x => x % mod).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-method-group", a.CountBy(Key29).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-comparer", words.CountBy(x => x, StringComparer.OrdinalIgnoreCase).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-string-keys", words.CountBy(x => x!.Length).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-tuple-keys", a.CountBy(x => (x % 2, x % 3)).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-keyword-parameter", a.CountBy(@event => @event % 3).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-empty-array", Array.Empty<int>().CountBy(x => x).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-empty-list", new List<int>().CountBy(x => x).Select(p => p.Key + "=" + p.Value).ToArray());
        Value("b29-countby-count", a.CountBy(x => x % 3).Count());
        Value("b29-countby-sum", a.CountBy(x => x % 3).Sum(p => p.Value));
        Value("b29-countby-any", a.CountBy(x => x % 3).Any());
        Value("b29-countby-first", a.CountBy(x => x % 3).First().Key);
        Value("b29-countby-last", a.CountBy(x => x % 3).Last().Key);
        Line("b29-countby-orderby", a.CountBy(x => x % 5).OrderByDescending(p => p.Value).ThenBy(p => p.Key).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-where", a.CountBy(x => x % 5).Where(p => p.Value > 1).Select(p => p.Key).ToArray());
        Line("b29-countby-skip-take", a.CountBy(x => x).Skip(1).Take(2).Select(p => p.Key).ToArray());
        Value("b29-countby-todictionary", a.CountBy(x => x % 4).ToDictionary(p => p.Key, p => p.Value).Count);
        Value("b29-countby-tolist", a.CountBy(x => x % 3).ToList().Count);
        Value("b29-countby-show-root", Show(a.CountBy(x => x % 3)));
        // Arguments are checked when the call is made; the rest runs when the result is enumerated.
        Outcome("b29-countby-null-source", () => { var q = ((int[])null!).CountBy(x => x); return "created"; });
        Outcome("b29-countby-null-source-chain", () => Show(((int[])null!).CountBy(x => x).ToArray()));
        Outcome("b29-countby-null-selector", () => { var q = a.CountBy((Func<int, int>)null!); return "created"; });
        Outcome("b29-countby-null-selector-chain", () => Show(a.CountBy((Func<int, int>)null!).ToArray()));
        Outcome("b29-countby-deferred", () => { var q = a.CountBy(x => { FamilyLog.Log.Add("key" + x); return x; }); FamilyLog.Log.Add("created"); var n = q.Count(); FamilyLog.Log.Add("counted"); return n; }); Value("b29-countby-deferred-log", TakeLog());
        Outcome("b29-countby-twice", () => { var q = a.CountBy(x => { FamilyLog.Log.Add("key" + x); return x % 2; }); return q.Count() + q.Count(); }); Value("b29-countby-twice-log", TakeLog());
        // The source enumerator stays open until the result is done.
        Outcome("b29-countby-traced", () => Show(new TracedSource<int>("t", 1, 2, 3, 2).CountBy(x => x).Select(p => p.Key + "=" + p.Value).ToArray())); Value("b29-countby-traced-log", TakeLog());
        Outcome("b29-countby-traced-first", () => Show(new TracedSource<int>("t", 1, 2, 3, 2).CountBy(x => x).First().Key)); Value("b29-countby-traced-first-log", TakeLog());
        Outcome("b29-countby-traced-any", () => Show(new TracedSource<int>("t", 1, 2).CountBy(x => x).Any())); Value("b29-countby-traced-any-log", TakeLog());
        Outcome("b29-countby-traced-empty", () => Show(new TracedSource<int>("t").CountBy(x => x).ToArray())); Value("b29-countby-traced-empty-log", TakeLog());
        Outcome("b29-countby-traced-throws", () => Show(new TracedSource<int>("t", 1, 2, 3).CountBy(x => x == 3 ? throw new InvalidOperationException("key") : x).ToArray())); Value("b29-countby-traced-throws-log", TakeLog());
        Outcome("b29-countby-traced-downstream-throws", () => Show(new TracedSource<int>("t", 1, 2, 3).CountBy(x => x).Select(p => p.Key == 2 ? throw new InvalidOperationException("down") : p.Key).ToArray())); Value("b29-countby-traced-downstream-throws-log", TakeLog());
        // Keys: null and the dictionary's order.
        Outcome("b29-countby-null-key", () => Show(words.Append(null).CountBy(x => x).Select(p => p.Key + "=" + p.Value).ToArray()));
        Outcome("b29-countby-selector-throws", () => Show(a.CountBy(x => 12 / (x - 3)).ToArray()));
        Line("b29-countby-negative-keys", new[] { -3, 5, -3, 7, 5, -3 }.CountBy(x => x).Select(p => p.Key + "=" + p.Value).ToArray());
        // A captured variable another lambda writes keeps the delegate; a static it reads is read at each call.
        int bias = 1; Func<int> bump = () => ++bias;
        Outcome("b29-countby-written-by-other-lambda", () => Show(a.CountBy(x => x + bias + bump()).Select(p => p.Key + "=" + p.Value).ToArray())); Value("b29-countby-bias-after", bias);
        Bias29 = 0;
        Outcome("b29-countby-static-moves", () => Show(a.CountBy(x => x + Bias29++).Select(p => p.Key + "=" + p.Value).ToArray())); Value("b29-countby-static-after", Bias29);
        // AggregateBy: the seed form, the seed factory form, a comparer, and the order of calls.
        Line("b29-aggregateby-seed", a.AggregateBy(x => x % 2, 0, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-seed-long", a.AggregateBy(x => x % 2, 10L, (acc, x) => acc * 2 + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-seed-factory", a.AggregateBy(x => x % 3, key => key * 100, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-seed-string", a.AggregateBy(x => x % 2, "", (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-comparer", words.AggregateBy(x => x, 0, (acc, x) => acc + x!.Length, StringComparer.OrdinalIgnoreCase).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-comparer-factory", words.AggregateBy(x => x, key => key!.Length, (acc, x) => acc + x!.Length, StringComparer.OrdinalIgnoreCase).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-list-captured", list.AggregateBy(x => x % mod, 0, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-empty-array", Array.Empty<int>().AggregateBy(x => x, 0, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-empty-list", new List<int>().AggregateBy(x => x, k => k, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Value("b29-aggregateby-count", a.AggregateBy(x => x % 3, 0, (acc, x) => acc + x).Count());
        Value("b29-aggregateby-max", a.AggregateBy(x => x % 3, 0, (acc, x) => acc + x).Max(p => p.Value));
        Line("b29-aggregateby-orderby", a.AggregateBy(x => x % 4, 0, (acc, x) => acc + x).OrderBy(p => p.Value).Select(p => p.Key).ToArray());
        Outcome("b29-aggregateby-null-source", () => { var q = ((int[])null!).AggregateBy(x => x, 0, (acc, x) => acc + x); return "created"; });
        Outcome("b29-aggregateby-null-selector", () => { var q = a.AggregateBy((Func<int, int>)null!, 0, (acc, x) => acc + x); return "created"; });
        Outcome("b29-aggregateby-null-func", () => { var q = a.AggregateBy(x => x, 0, (Func<int, int, int>)null!); return "created"; });
        Outcome("b29-aggregateby-null-seed-selector", () => { var q = a.AggregateBy(x => x, (Func<int, int>)null!, (acc, x) => acc + x); return "created"; });
        Outcome("b29-aggregateby-null-seed-selector-and-func", () => { var q = a.AggregateBy(x => x, (Func<int, int>)null!, (Func<int, int, int>)null!); return "created"; });
        Outcome("b29-aggregateby-deferred", () => { var q = a.AggregateBy(x => { FamilyLog.Log.Add("key" + x); return x % 2; }, 0, (acc, x) => { FamilyLog.Log.Add("add" + x); return acc + x; }); FamilyLog.Log.Add("created"); var n = q.Count(); FamilyLog.Log.Add("counted"); return n; }); Value("b29-aggregateby-deferred-log", TakeLog());
        Outcome("b29-aggregateby-seed-factory-calls", () => Show(a.AggregateBy(x => x % 3, key => { FamilyLog.Log.Add("seed" + key); return key; }, (acc, x) => { FamilyLog.Log.Add("f" + x); return acc + x; }).ToArray().Length)); Value("b29-aggregateby-seed-factory-calls-log", TakeLog());
        Outcome("b29-aggregateby-overflow", () => Show(new[] { int.MaxValue, 1 }.AggregateBy(x => 0, 0, (acc, x) => checked(acc + x)).ToArray()));
        Outcome("b29-aggregateby-func-throws", () => Show(a.AggregateBy(x => x % 2, 0, (acc, x) => x == 2 ? throw new InvalidOperationException("func") : acc + x).ToArray()));
        Outcome("b29-aggregateby-null-key", () => Show(words.Append(null).AggregateBy(x => x, 0, (acc, x) => acc + 1).ToArray()));
        Outcome("b29-aggregateby-traced", () => Show(new TracedSource<int>("t", 1, 2, 3, 2).AggregateBy(x => x, 0, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray())); Value("b29-aggregateby-traced-log", TakeLog());
        Outcome("b29-aggregateby-traced-first", () => Show(new TracedSource<int>("t", 1, 2, 3, 2).AggregateBy(x => x, 0, (acc, x) => acc + x).First().Key)); Value("b29-aggregateby-traced-first-log", TakeLog());
        Outcome("b29-aggregateby-written-by-func", () => { int total = 0; return Show(a.AggregateBy(x => x % 2, 0, (acc, x) => { total += x; return acc + total; }).Select(p => p.Key + "=" + p.Value).ToArray()); });
        // Shapes that stay on the BCL: a source that is itself a query, a generic method, an anonymous key, a checked context.
        Line("b29-countby-after-where", a.Where(x => x > 1).CountBy(x => x % 2).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-after-select", a.Select(x => x + 1).AggregateBy(x => x % 2, 0, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-countby-twice-in-chain", a.CountBy(x => x % 4).Select(p => p.Key).CountBy(k => k % 2).Select(p => p.Key + "=" + p.Value).ToArray());
        Value("b29-countby-generic", Generic29(a));
        Value("b29-countby-generic-aggregateby", Generic29(list));
        Line("b29-countby-anonymous-key", a.CountBy(x => new { Parity = x % 2 }).Select(p => p.Key.Parity + "=" + p.Value).ToArray());
        Line("b29-countby-checked", checked(a.CountBy(x => x % 3).Select(p => p.Key + "=" + p.Value).ToArray()));
        // Shuffle: only the multiset, the count, the timing of the calls and the exceptions are compared, never the order. The chain before Shuffle is planned as the chain before ToArray or ToList, which the BCL's
        // shuffle iterator takes the array or list of; Shuffle straight on a source has nothing to fuse; after Shuffle any other operator keeps the BCL (it reads the source in its own way).
        Line("b29-shuffle-where-array", Sorted29(a.Where(x => x > 1).Shuffle().ToArray()));
        Line("b29-shuffle-select-array", Sorted29(a.Select(x => x * 2).Shuffle().ToArray()));
        Line("b29-shuffle-where-select-list", SortedList29(a.Where(x => x > 1).Select(x => x + 1).Shuffle().ToList()));
        Line("b29-shuffle-list-source", Sorted29(list.Where(x => x > 1).Shuffle().ToArray()));
        Line("b29-shuffle-captured", Sorted29(a.Where(x => x > mod).Shuffle().ToArray()));
        Line("b29-shuffle-skip-take", Sorted29(a.Skip(1).Take(4).Shuffle().ToArray()));
        Line("b29-shuffle-distinct", Sorted29(a.Distinct().Shuffle().ToArray()));
        Line("b29-shuffle-orderby", Sorted29(a.OrderBy(x => -x).Shuffle().ToArray()));
        Line("b29-shuffle-twice", Sorted29(a.Where(x => x > 1).Shuffle().Shuffle().ToArray()));
        Line("b29-shuffle-as-enumerable", Sorted29(a.Where(x => x > 1).AsEnumerable().Shuffle().ToArray()));
        Line("b29-shuffle-static-call", Sorted29(Enumerable.ToArray(Enumerable.Shuffle(a.Where(x => x > 1)))));
        Line("b29-shuffle-after-countby", Sorted29(a.CountBy(x => x % 3).Select(p => p.Value).Shuffle().ToArray()));
        Line("b29-shuffle-empty-array", Sorted29(Array.Empty<int>().Where(x => x > 1).Shuffle().ToArray()));
        Line("b29-shuffle-empty-result", Sorted29(a.Where(x => x > 100).Shuffle().ToArray()));
        Value("b29-shuffle-length", a.Where(x => x > 1).Shuffle().ToArray().Length);
        Value("b29-shuffle-anonymous", a.Select(x => new { x }).Shuffle().ToArray().Length);
        Outcome("b29-shuffle-traced", () => Show(Sorted29(new TracedSource<int>("t", 1, 2, 3).Where(x => x > 1).Shuffle().ToArray()))); Value("b29-shuffle-traced-log", TakeLog());
        Outcome("b29-shuffle-select-calls", () => Show(Sorted29(a.Select(x => { FamilyLog.Log.Add("s" + x); return x; }).Shuffle().ToArray()))); Value("b29-shuffle-select-calls-log", TakeLog());
        Outcome("b29-shuffle-upstream-throws", () => Show(Sorted29(a.Select(x => 12 / (x - 3)).Shuffle().ToArray())));
        Outcome("b29-shuffle-null-source", () => Show(Sorted29(((int[])null!).Where(x => x > 1).Shuffle().ToArray())));
        Outcome("b29-shuffle-deferred-variable", () => { var q = a.Where(x => { FamilyLog.Log.Add("w" + x); return true; }).Shuffle(); FamilyLog.Log.Add("created"); return Show(Sorted29(q.ToArray())); }); Value("b29-shuffle-deferred-variable-log", TakeLog());
        Line("b29-shuffle-bare-array", Sorted29(a.Shuffle().ToArray()));
        Line("b29-shuffle-bare-list", SortedList29(list.Shuffle().ToList()));
        Value("b29-shuffle-count", a.Where(x => x > 1).Shuffle().Count());
        Value("b29-shuffle-any", a.Where(x => x > 1).Shuffle().Any());
        Value("b29-shuffle-contains", a.Shuffle().Contains(14));
        Value("b29-shuffle-sum", a.Where(x => x > 1).Shuffle().Sum());
        Value("b29-shuffle-first-member", Array.IndexOf(a, a.Where(x => x > 1).Shuffle().First()) >= 0);
        Value("b29-shuffle-take-length", a.Where(x => x > 1).Shuffle().Take(3).ToArray().Length);
        Line("b29-shuffle-then-select", Sorted29(a.Where(x => x > 1).Shuffle().Select(x => x + 1).ToArray()));
        Outcome("b29-shuffle-traced-count", () => Show(new TracedSource<int>("t", 1, 2, 3).Shuffle().Count())); Value("b29-shuffle-traced-count-log", TakeLog());
        Line("b29-countby-static-call", Enumerable.CountBy(a, x => x % 3).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b29-aggregateby-static-call", Enumerable.AggregateBy(a, x => x % 3, 0, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
    }

    static int[] Sorted29(int[] values) { var copy = (int[])values.Clone(); Array.Sort(copy); return copy; }
    static List<int> SortedList29(List<int> values) { var copy = new List<int>(values); copy.Sort(); return copy; }

    static string Generic29<T>(IEnumerable<T> source) where T : notnull => string.Join(",", source.CountBy(x => x).Select(p => p.Key + "=" + p.Value)) + "|" + string.Join(",", source.AggregateBy(x => x, 0, (acc, x) => acc + 1).Select(p => p.Key + "=" + p.Value));
}
