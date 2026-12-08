#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// LINQ-100 PR 2d: Min and Max of a type with no numeric overload (plain, with a comparer, with a selector), MinBy and MaxBy (with and without a comparer) and Aggregate in its three forms, over sequences of every length around one, with traced lambdas and a traced
// comparer so that a lambda or a comparison made twice, not at all, in the other order or after the exception shows in the log. Keys and elements with nulls at the start, in the middle and everywhere, and equal keys, which decide which item a MinBy returns.
internal static partial class Program
{
    private sealed class GxComparer<T> : IComparer<T>
    {
        public int Compare(T? x, T? y)
        {
            FamilyLog.Log.Add("c" + x + "," + y);
            return Comparer<T>.Default.Compare(x, y);
        }
    }

    private static string? GxText(int x) { FamilyLog.Log.Add("t" + x); return x % 3 == 0 ? null : "k" + x % 4; }

    private static int? GxNullable(int x) { FamilyLog.Log.Add("n" + x); return x % 2 == 0 ? null : x % 5; }

    private static int GxKey(int x) { FamilyLog.Log.Add("k" + x); return x % 3; }

    private static string? GxKeyText(int x) { FamilyLog.Log.Add("s" + x); return x % 4 == 0 ? null : "m" + x % 3; }

    private static int GxFold(int total, int x) { FamilyLog.Log.Add("f" + total + "," + x); return total * 3 + x; }

    [CorpusEntry] static void ExtremesByAndAggregate()
    {
        var sets = new[] { new int[0], new[] { 3 }, new[] { 4 }, new[] { 4, 4 }, new[] { 3, 6, 9 }, new[] { 3, 4, 6 }, new[] { 2, 3, 4, 5 }, new[] { 4, 3, 5, 6, 9, 8 }, new[] { 1, 5, 1, 5, 2 } };
        foreach (var a in sets)
        {
            var id = a.Length == 0 ? "empty" : string.Join("_", a);
            var list = new List<int>(a);
            IEnumerable<int> seq = a;
            Outcome($"eba-min-text-{id}", () => Show(a.Select(x => GxText(x)).Min())); Value($"eba-min-text-log-{id}", TakeLog());
            Outcome($"eba-max-text-{id}", () => Show(a.Select(x => GxText(x)).Max())); Value($"eba-max-text-log-{id}", TakeLog());
            Outcome($"eba-max-text-comparer-{id}", () => Show(a.Select(x => GxText(x)).Max(new GxComparer<string?>()))); Value($"eba-max-text-comparer-log-{id}", TakeLog());
            Outcome($"eba-min-text-where-{id}", () => Show(a.Where(x => x > 2).Select(x => GxText(x)).Min())); Value($"eba-min-text-where-log-{id}", TakeLog());
            Outcome($"eba-min-nullable-comparer-{id}", () => Show(a.Select(x => GxNullable(x)).Min(new GxComparer<int?>()))); Value($"eba-min-nullable-comparer-log-{id}", TakeLog());
            Outcome($"eba-max-int-comparer-{id}", () => Show(a.Max(new GxComparer<int>()))); Value($"eba-max-int-comparer-log-{id}", TakeLog());
            Outcome($"eba-min-int-comparer-list-{id}", () => Show(list.Min(new GxComparer<int>()))); Value($"eba-min-int-comparer-list-log-{id}", TakeLog());
            Outcome($"eba-min-int-comparer-select-{id}", () => Show(a.Select(x => x * 2).Min(new GxComparer<int>()))); Value($"eba-min-int-comparer-select-log-{id}", TakeLog());
            Outcome($"eba-max-selector-text-{id}", () => Show(a.Max(x => GxText(x)))); Value($"eba-max-selector-text-log-{id}", TakeLog());
            Outcome($"eba-min-selector-char-{id}", () => Show(a.Min(x => (char)('a' + x % 5)))); Value($"eba-min-selector-char-log-{id}", TakeLog());
            Outcome($"eba-min-selector-short-where-{id}", () => Show(a.Where(x => x > 3).Min(x => (short)(x * 3)))); Value($"eba-min-selector-short-where-log-{id}", TakeLog());

            Outcome($"eba-minby-{id}", () => Show(a.MinBy(x => GxKey(x)))); Value($"eba-minby-log-{id}", TakeLog());
            Outcome($"eba-maxby-{id}", () => Show(a.MaxBy(x => GxKey(x)))); Value($"eba-maxby-log-{id}", TakeLog());
            Outcome($"eba-minby-comparer-{id}", () => Show(a.MinBy(x => GxKey(x), new GxComparer<int>()))); Value($"eba-minby-comparer-log-{id}", TakeLog());
            Outcome($"eba-maxby-text-key-{id}", () => Show(a.MaxBy(x => GxKeyText(x)))); Value($"eba-maxby-text-key-log-{id}", TakeLog());
            Outcome($"eba-minby-text-key-comparer-{id}", () => Show(a.MinBy(x => GxKeyText(x), new GxComparer<string?>()))); Value($"eba-minby-text-key-comparer-log-{id}", TakeLog());
            Outcome($"eba-minby-nullable-key-{id}", () => Show(a.MinBy(x => GxNullable(x)))); Value($"eba-minby-nullable-key-log-{id}", TakeLog());
            Outcome($"eba-maxby-nullable-key-where-{id}", () => Show(a.Where(x => x > 2).MaxBy(x => GxNullable(x)))); Value($"eba-maxby-nullable-key-where-log-{id}", TakeLog());
            Outcome($"eba-minby-text-element-{id}", () => Show(a.Select(x => GxText(x)).MinBy(s => s == null ? -1 : s.Length))); Value($"eba-minby-text-element-log-{id}", TakeLog());
            Outcome($"eba-maxby-list-{id}", () => Show(list.Select(x => x + 1).MaxBy(x => GxKey(x)))); Value($"eba-maxby-list-log-{id}", TakeLog());
            Outcome($"eba-minby-sequence-{id}", () => Show(seq.Where(x => x > 1).MinBy(x => GxKey(x)))); Value($"eba-minby-sequence-log-{id}", TakeLog());
            Outcome($"eba-min-sequence-comparer-{id}", () => Show(seq.Select(x => x + 1).Min(new GxComparer<int>()))); Value($"eba-min-sequence-comparer-log-{id}", TakeLog());

            Outcome($"eba-aggregate-{id}", () => Show(a.Aggregate((total, x) => GxFold(total, x)))); Value($"eba-aggregate-log-{id}", TakeLog());
            Outcome($"eba-aggregate-seed-{id}", () => Show(a.Aggregate(7, (total, x) => GxFold(total, x)))); Value($"eba-aggregate-seed-log-{id}", TakeLog());
            Outcome($"eba-aggregate-seed-result-{id}", () => Show(a.Aggregate("s", (text, x) => text + x, text => text.Length))); Value($"eba-aggregate-seed-result-log-{id}", TakeLog());
            Outcome($"eba-aggregate-where-{id}", () => Show(a.Where(x => x > 2).Aggregate((total, x) => total - x))); Value($"eba-aggregate-where-log-{id}", TakeLog());
            Outcome($"eba-aggregate-select-seed-{id}", () => Show(a.Select(x => x * 2).Aggregate(1L, (total, x) => total * 3 + x))); Value($"eba-aggregate-select-seed-log-{id}", TakeLog());
            Outcome($"eba-aggregate-text-{id}", () => Show(a.Select(x => GxText(x)).Aggregate((joined, x) => joined + "|" + x))); Value($"eba-aggregate-text-log-{id}", TakeLog());
            Outcome($"eba-aggregate-list-{id}", () => Show(list.Aggregate(0, (total, x) => total + x * x))); Value($"eba-aggregate-list-log-{id}", TakeLog());
            Outcome($"eba-aggregate-sequence-{id}", () => Show(seq.Where(x => x > 1).Aggregate(2, (total, x) => total * x, total => total + 1))); Value($"eba-aggregate-sequence-log-{id}", TakeLog());
        }
    }
}
