#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Batch 18: Join, LeftJoin, RightJoin, GroupJoin, GroupBy and ToLookup compiled with the BCL's own lookup structure. Each family is compared with the BCL on the order in which the
// outer and the inner sequence are read, when exceptions fire, null keys, comparer calls, group and element order, argument names and disposal.

// A key type whose equality is observable: Equals and GetHashCode log every call.
internal sealed class TracedKey : IEquatable<TracedKey>
{
    internal readonly int Id;
    internal TracedKey(int id) { Id = id; }
    public bool Equals(TracedKey? other) { FamilyLog.Log.Add("keq" + Id + "," + other?.Id); return other != null && Id % 3 == other.Id % 3; }
    public override bool Equals(object? obj) => Equals(obj as TracedKey);
    public override int GetHashCode() { FamilyLog.Log.Add("khash" + Id); return Id % 3; }
    public override string ToString() => "K" + Id;
}

// Comparer that treats strings case-insensitively and logs, for the comparer-argument rows.
internal sealed class TraceStringComparer : IEqualityComparer<string?>
{
    public bool Equals(string? x, string? y) { FamilyLog.Log.Add("seq" + x + "," + y); return string.Equals(x, y, StringComparison.OrdinalIgnoreCase); }
    public int GetHashCode(string? value) { FamilyLog.Log.Add("shash" + value); return value == null ? -1 : StringComparer.OrdinalIgnoreCase.GetHashCode(value); }
}

internal static partial class Program
{
    static string TakeLog() => FamilyLog.Take();

    static void Batch18()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        int[] none = Array.Empty<int>();
        string?[] outerNames = { "a", null, "B", "b", "c", null };
        string?[] innerNames = { "A", "b", null, "B", "d", "a" };

        // Join: overloads, shapes after it, key types
        Line("join-basic", a.Join(b, x => x % 3, y => y % 3, (x, y) => x * 100 + y).ToArray());
        Line("join-tolist", a.Join(b, x => x, y => y, (x, y) => x * 100 + y).ToList());
        Line("join-where-select", a.Join(b, x => x % 3, y => y % 3, (x, y) => x * 100 + y).Where(v => v > 101).Select(v => v + 1).ToArray());
        Line("join-select-skip", a.Join(b, x => x, y => y, (x, y) => x * 100 + y).Select(v => v + 1).Skip(1).ToArray()); // fallback
        Line("join-strings-comparer", outerNames.Join(innerNames, x => x, y => y, (x, y) => x + "/" + y, StringComparer.OrdinalIgnoreCase).ToArray());
        Line("join-strings-default", outerNames.Join(innerNames, x => x, y => y, (x, y) => x + "/" + y).ToArray());
        Line("join-tuple-key", a.Join(b, x => (x % 2, x % 3), y => (y % 2, y % 3), (x, y) => x * 100 + y).ToArray());
        Line("join-list-sources", new List<int>(a).Join(new List<int>(b), x => x, y => y, (x, y) => x * 100 + y).ToArray());
        var tracedKeysOuter = new[] { 1, 2, 4, 5 };
        var tracedKeysInner = new[] { 7, 3, 8 };
        Line("join-traced-key", tracedKeysOuter.Join(tracedKeysInner, x => new TracedKey(x), y => new TracedKey(y), (x, y) => x * 10 + y).ToArray()); Value("join-traced-key-log", TakeLog());
        Line("join-traced-comparer", a.Join(b, x => x, y => y, (x, y) => x * 100 + y, new TraceComparer()).ToArray()); Value("join-traced-comparer-log", TakeLog());
        Line("join-string-comparer-trace", outerNames.Join(innerNames, x => x, y => y, (x, y) => x + "/" + y, new TraceStringComparer()).ToArray()); Value("join-string-comparer-trace-log", TakeLog());

        // Join: reading order and laziness
        Line("join-order", new TracedSource<int>("outer", 1, 2, 4).Join(new TracedSource<int>("inner", 4, 1), x => { FamilyLog.Log.Add("ok" + x); return x; }, y => { FamilyLog.Log.Add("ik" + y); return y; }, (x, y) => { FamilyLog.Log.Add("rs" + x + y); return x * 10 + y; }).ToArray()); Value("join-order-log", TakeLog());
        Line("join-empty-outer", new TracedSource<int>("outer").Join(new TracedSource<int>("inner", 1, 2), x => x, y => y, (x, y) => x + y).ToArray()); Value("join-empty-outer-log", TakeLog());
        Line("join-empty-inner", new TracedSource<int>("outer", 1, 2, 3).Join(new TracedSource<int>("inner"), x => { FamilyLog.Log.Add("ok" + x); return x; }, y => y, (x, y) => x + y).ToArray()); Value("join-empty-inner-log", TakeLog());
        Line("join-null-inner-only", new TracedSource<string?>("outer", "a", "b").Join(new TracedSource<string?>("inner", null, null), x => { FamilyLog.Log.Add("ok" + x); return x; }, y => y, (x, y) => x + y).ToArray()); Value("join-null-inner-only-log", TakeLog());
        Line("join-no-match", new TracedSource<int>("outer", 1, 2).Join(new TracedSource<int>("inner", 8, 9), x => { FamilyLog.Log.Add("ok" + x); return x; }, y => y, (x, y) => x + y).ToArray()); Value("join-no-match-log", TakeLog());
        Value("join-deferred", Pairs(Deferred17(new TracedSource<int>("outer", 1), new TracedSource<int>("inner", 1)))); Value("join-deferred-log", TakeLog());
        Outcome("join-result-throws", () => Show(new TracedSource<int>("outer", 1, 2, 3).Join(new TracedSource<int>("inner", 2, 3), x => x, y => y, (x, y) => y == 3 ? throw new ReviewProbe() : x + y).ToArray())); Value("join-result-throws-log", TakeLog());
        Outcome("join-inner-key-throws", () => Show(new TracedSource<int>("outer", 1, 2, 3).Join(new TracedSource<int>("inner", 2, 3), x => x, y => y == 3 ? throw new ReviewProbe() : y, (x, y) => x + y).ToArray())); Value("join-inner-key-throws-log", TakeLog());
        Outcome("join-outer-key-throws", () => Show(new TracedSource<int>("outer", 1, 2, 3).Join(new TracedSource<int>("inner", 2, 3), x => x == 2 ? throw new ReviewProbe() : x, y => y, (x, y) => x + y).ToArray())); Value("join-outer-key-throws-log", TakeLog());
        ErrorP("join-null-outer", () => ((int[])null!).Join(b, x => x, y => y, (x, y) => x + y).ToArray());
        ErrorP("join-null-inner", () => a.Join((int[])null!, x => x, y => y, (x, y) => x + y).ToArray());
        ErrorP("join-null-both", () => ((int[])null!).Join((int[])null!, x => x, y => y, (x, y) => x + y).ToArray());
        ErrorP("join-null-outer-key", () => a.Join(b, (Func<int, int>)null!, y => y, (x, y) => x + y).ToArray()); // fallback
        Line("join-empty-both", none.Join(none, x => x, y => y, (x, y) => x + y).ToArray());

        // LeftJoin and RightJoin (.NET 10): unmatched elements get the default of the missing side
        Line("leftjoin-basic", a.LeftJoin(b, x => x, y => y, (x, y) => x * 100 + y).ToArray());
        Line("leftjoin-tolist", a.LeftJoin(b, x => x, y => y, (x, y) => x * 100 + y).ToList());
        Line("leftjoin-where", a.LeftJoin(b, x => x, y => y, (x, y) => x * 100 + y).Where(v => v % 2 == 0).ToArray());
        Line("leftjoin-comparer", outerNames.LeftJoin(innerNames, x => x, y => y, (x, y) => x + "/" + y, StringComparer.OrdinalIgnoreCase).ToArray());
        Line("leftjoin-null-keys", outerNames.LeftJoin(innerNames, x => x, y => y, (x, y) => x + "/" + y).ToArray());
        Line("leftjoin-order", new TracedSource<int>("outer", 1, 2, 4).LeftJoin(new TracedSource<int>("inner", 4, 1), x => { FamilyLog.Log.Add("ok" + x); return x; }, y => { FamilyLog.Log.Add("ik" + y); return y; }, (x, y) => { FamilyLog.Log.Add("rs" + x + y); return x * 10 + y; }).ToArray()); Value("leftjoin-order-log", TakeLog());
        Line("leftjoin-empty-outer", new TracedSource<int>("outer").LeftJoin(new TracedSource<int>("inner", 1, 2), x => x, y => y, (x, y) => x + y).ToArray()); Value("leftjoin-empty-outer-log", TakeLog());
        Line("leftjoin-empty-inner", new TracedSource<int>("outer", 1, 2).LeftJoin(new TracedSource<int>("inner"), x => x, y => y, (x, y) => x * 10 + y).ToArray()); Value("leftjoin-empty-inner-log", TakeLog());
        Line("leftjoin-traced-comparer", a.LeftJoin(b, x => x, y => y, (x, y) => x * 100 + y, new TraceComparer()).ToArray()); Value("leftjoin-traced-comparer-log", TakeLog());
        ErrorP("leftjoin-null-inner", () => a.LeftJoin((int[])null!, x => x, y => y, (x, y) => x + y).ToArray());
        Line("rightjoin-basic", a.RightJoin(b, x => x, y => y, (x, y) => x * 100 + y).ToArray());
        Line("rightjoin-tolist", a.RightJoin(b, x => x, y => y, (x, y) => x * 100 + y).ToList());
        Line("rightjoin-select", a.RightJoin(b, x => x, y => y, (x, y) => x * 100 + y).Select(v => v + 1).ToArray());
        Line("rightjoin-comparer", outerNames.RightJoin(innerNames, x => x, y => y, (x, y) => x + "/" + y, StringComparer.OrdinalIgnoreCase).ToArray());
        Line("rightjoin-null-keys", outerNames.RightJoin(innerNames, x => x, y => y, (x, y) => x + "/" + y).ToArray());
        Line("rightjoin-order", new TracedSource<int>("outer", 1, 2, 4).RightJoin(new TracedSource<int>("inner", 4, 1), x => { FamilyLog.Log.Add("ok" + x); return x; }, y => { FamilyLog.Log.Add("ik" + y); return y; }, (x, y) => { FamilyLog.Log.Add("rs" + x + y); return x * 10 + y; }).ToArray()); Value("rightjoin-order-log", TakeLog());
        Line("rightjoin-empty-outer", new TracedSource<int>("outer").RightJoin(new TracedSource<int>("inner", 1, 2), x => x, y => y, (x, y) => x * 10 + y).ToArray()); Value("rightjoin-empty-outer-log", TakeLog());
        Line("rightjoin-empty-inner", new TracedSource<int>("outer", 1, 2).RightJoin(new TracedSource<int>("inner"), x => x, y => y, (x, y) => x + y).ToArray()); Value("rightjoin-empty-inner-log", TakeLog());
        Line("rightjoin-traced-comparer", a.RightJoin(b, x => x, y => y, (x, y) => x * 100 + y, new TraceComparer()).ToArray()); Value("rightjoin-traced-comparer-log", TakeLog());
        ErrorP("rightjoin-null-outer", () => ((int[])null!).RightJoin(b, x => x, y => y, (x, y) => x + y).ToArray());

        // GroupJoin: the group is handed to the result selector, so only a selector that uses it through string.Join or string.Concat (or not at all) is compiled
        Line("groupjoin-join", a.GroupJoin(b, x => x, y => y, (x, ys) => x + ":" + string.Join("+", ys)).ToArray());
        Line("groupjoin-unused", a.GroupJoin(b, x => x, y => y, (x, ys) => x * 2).ToArray());
        Line("groupjoin-comparer", outerNames.GroupJoin(innerNames, x => x, y => y, (x, ys) => x + ":" + string.Join("+", ys), StringComparer.OrdinalIgnoreCase).ToArray());
        Line("groupjoin-null-keys", outerNames.GroupJoin(innerNames, x => x, y => y, (x, ys) => x + ":" + string.Join("+", ys)).ToArray());
        Line("groupjoin-order", new TracedSource<int>("outer", 1, 2, 4).GroupJoin(new TracedSource<int>("inner", 4, 1, 4), x => { FamilyLog.Log.Add("ok" + x); return x; }, y => { FamilyLog.Log.Add("ik" + y); return y; }, (x, ys) => { FamilyLog.Log.Add("rs" + x); return x + ":" + string.Join("+", ys); }).ToArray()); Value("groupjoin-order-log", TakeLog());
        Line("groupjoin-empty-outer", new TracedSource<int>("outer").GroupJoin(new TracedSource<int>("inner", 1), x => x, y => y, (x, ys) => x + ":" + string.Join("+", ys)).ToArray()); Value("groupjoin-empty-outer-log", TakeLog());
        Line("groupjoin-empty-inner", new TracedSource<int>("outer", 1, 2).GroupJoin(new TracedSource<int>("inner"), x => x, y => y, (x, ys) => x + ":" + string.Join("+", ys)).ToArray()); Value("groupjoin-empty-inner-log", TakeLog());
        Line("groupjoin-traced-comparer", a.GroupJoin(b, x => x, y => y, (x, ys) => x + ":" + string.Join("+", ys), new TraceComparer()).ToArray()); Value("groupjoin-traced-comparer-log", TakeLog());
        Line("groupjoin-count", a.GroupJoin(b, x => x, y => y, (x, ys) => x + ":" + ys.Count()).ToArray()); // fallback
        Line("groupjoin-escape", a.GroupJoin(b, x => x, y => y, (x, ys) => ys).ToArray().Select(g => string.Join("+", g))); // fallback
        Line("groupjoin-type", a.GroupJoin(b, x => x, y => y, (x, ys) => ys is IList<int>).ToArray()); // fallback
        ErrorP("groupjoin-null-inner", () => a.GroupJoin((int[])null!, x => x, y => y, (x, ys) => x).ToArray());

        // GroupBy: every overload; groups in first-occurrence order, elements in encounter order, null keys kept
        Line("groupby-key", a.GroupBy(x => x % 3).Select(g => g.Key).ToArray());
        Line("groupby-key-join", a.GroupBy(x => x % 3).Select(g => g.Key + ":" + string.Join("+", g)).ToArray());
        Line("groupby-element", a.GroupBy(x => x % 3, x => x * 10).Select(g => g.Key + ":" + string.Join("+", g)).ToList());
        Line("groupby-comparer", innerNames.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Select(g => g.Key + ":" + string.Join("+", g)).ToArray());
        Line("groupby-element-comparer", innerNames.GroupBy(x => x, x => x + "!", StringComparer.OrdinalIgnoreCase).Select(g => g.Key + ":" + string.Join("+", g)).ToArray());
        Line("groupby-result", a.GroupBy(x => x % 3, (k, g) => k * 10).ToArray());
        Line("groupby-result-join", a.GroupBy(x => x % 3, (k, g) => k + ":" + string.Join("+", g)).ToArray());
        Line("groupby-element-result", a.GroupBy(x => x % 3, x => x * 10, (k, g) => k + ":" + string.Join("+", g)).ToArray());
        Line("groupby-result-comparer", innerNames.GroupBy(x => x, (k, g) => k + ":" + string.Join("+", g), StringComparer.OrdinalIgnoreCase).ToArray());
        Line("groupby-element-result-comparer", innerNames.GroupBy(x => x, x => x + "!", (k, g) => k + ":" + string.Join("+", g), StringComparer.OrdinalIgnoreCase).ToArray());
        Line("groupby-null-keys", outerNames.GroupBy(x => x).Select(g => (g.Key ?? "<null>") + ":" + string.Join("+", g)).ToArray());
        Line("groupby-where-groups", a.GroupBy(x => x % 3).Where(g => g.Key != 1).Select(g => g.Key).ToArray());
        Line("groupby-skip-groups", a.GroupBy(x => x).Skip(1).Select(g => g.Key).ToArray());
        Line("groupby-select-where", a.GroupBy(x => x % 4).Select(g => g.Key * 3).Where(v => v > 0).ToArray());
        Line("groupby-list-source", new List<int>(a).GroupBy(x => x % 3).Select(g => g.Key).ToArray());
        Line("groupby-traced-key", tracedKeysOuter.GroupBy(x => new TracedKey(x)).Select(g => g.Key.ToString()).ToArray()); Value("groupby-traced-key-log", TakeLog());
        Line("groupby-traced-comparer", a.GroupBy(x => x, new TraceComparer()).Select(g => g.Key).ToArray()); Value("groupby-traced-comparer-log", TakeLog());
        Line("groupby-string-comparer-trace", innerNames.GroupBy(x => x, new TraceStringComparer()).Select(g => g.Key).ToArray()); Value("groupby-string-comparer-trace-log", TakeLog());
        Line("groupby-order", new TracedSource<int>("src", 4, 1, 4, 3).GroupBy(x => { FamilyLog.Log.Add("k" + x); return x % 3; }, x => { FamilyLog.Log.Add("e" + x); return x * 10; }).Select(g => { FamilyLog.Log.Add("g" + g.Key); return g.Key; }).ToArray()); Value("groupby-order-log", TakeLog());
        Line("groupby-empty", none.GroupBy(x => x).Select(g => g.Key).ToArray());
        Line("groupby-empty-traced", new TracedSource<int>("src").GroupBy(x => x).Select(g => g.Key).ToList()); Value("groupby-empty-traced-log", TakeLog());
        Outcome("groupby-key-throws", () => Show(new TracedSource<int>("src", 1, 2, 3).GroupBy(x => x == 2 ? throw new ReviewProbe() : x).Select(g => g.Key).ToArray())); Value("groupby-key-throws-log", TakeLog());
        Outcome("groupby-element-throws", () => Show(new TracedSource<int>("src", 1, 2, 3).GroupBy(x => x, x => x == 3 ? throw new ReviewProbe() : x).Select(g => g.Key).ToArray())); Value("groupby-element-throws-log", TakeLog());
        Outcome("groupby-select-throws", () => Show(new TracedSource<int>("src", 1, 2, 3).GroupBy(x => x).Select(g => g.Key == 2 ? throw new ReviewProbe() : g.Key).ToArray())); Value("groupby-select-throws-log", TakeLog());
        Outcome("groupby-result-throws", () => Show(new TracedSource<int>("src", 1, 2, 3).GroupBy(x => x, (k, g) => k == 2 ? throw new ReviewProbe() : k).ToArray())); Value("groupby-result-throws-log", TakeLog());
        ErrorP("groupby-null-source", () => ((int[])null!).GroupBy(x => x).Select(g => g.Key).ToArray());
        ErrorP("groupby-null-key-selector", () => a.GroupBy((Func<int, int>)null!).Select(g => g.Key).ToArray()); // fallback
        Line("groupby-escape-array", a.GroupBy(x => x % 3).ToArray().Select(g => g.Key + ":" + string.Join("+", g))); // fallback
        Line("groupby-escape-identity", a.GroupBy(x => x % 3).Select(g => g).ToArray().Select(g => g.Key)); // fallback
        Line("groupby-type", a.GroupBy(x => x % 3).Select(g => g is IList<int>).ToArray()); // fallback
        Line("groupby-count-group", a.GroupBy(x => x % 3).Select(g => g.Key + "=" + g.Count()).ToArray()); // fallback
        Line("groupby-where-escape", a.GroupBy(x => x % 3).Where(g => g.Count() > 1).Select(g => g.Key).ToArray()); // fallback

        // More keys than the lookup's first table holds (7): the table grows to 2n+1 and re-buckets the groups
        var many = new int[60]; for (var i = 0; i < many.Length; i++) many[i] = (i * 37) % 61;
        Line("groupby-many-keys", many.GroupBy(x => x % 23).Select(g => g.Key).ToArray());
        Line("groupby-many-keys-elements", many.GroupBy(x => x % 23, x => x * 2).Select(g => g.Key + ":" + string.Join("+", g)).ToArray());
        Line("groupby-many-traced", many.GroupBy(x => x, new TraceComparer()).Select(g => g.Key).ToArray()); Value("groupby-many-traced-log", TakeLog());
        Line("join-many-keys", many.Join(many, x => x % 23, y => y % 17, (x, y) => x * 100 + y).ToArray());
        Line("leftjoin-many-keys", many.LeftJoin(many, x => x % 23, y => y % 31, (x, y) => x * 100 + y).ToArray());
        Line("rightjoin-many-keys", many.RightJoin(many, x => x % 23, y => y % 31, (x, y) => x * 100 + y).ToArray());
        Line("groupjoin-many-keys", many.GroupJoin(many, x => x % 23, y => y % 29, (x, ys) => x + ":" + string.Join("+", ys)).ToArray());
        long?[] nullableKeys = { 1, null, 1, 2, null };
        Line("groupby-nullable-key", nullableKeys.GroupBy(x => x).Select(g => g.Key.HasValue ? g.Key.Value.ToString() : "null").ToArray());
        Line("join-nullable-key", nullableKeys.Join(nullableKeys, x => x, y => y, (x, y) => x + "/" + y).ToArray());

        // ToLookup returns the lookup itself
        Value("tolookup-count", a.ToLookup(x => x % 3).Count); // fallback
        Value("tolookup-null-key", outerNames.ToLookup(x => x).Count); // fallback

        // Pool: every exit returns what it rented exactly once
        using var pool = new PoolWatch();
        pool.Begin(); var probeBuffer = System.Buffers.ArrayPool<int>.Shared.Rent(16); System.Buffers.ArrayPool<int>.Shared.Return(probeBuffer); pool.End();
        Value("pool-listener-batch18", pool.Rents == 1 && pool.Returns == 1);
        Value("pool-join-success", Pooled(pool, () => string.Join(",", a.Join(b, x => x, y => y, (x, y) => x * 100 + y).ToArray())));
        Value("pool-join-throw", Pooled(pool, () => a.Join(b, x => x, y => y, (x, y) => x == 14 || x == 2 ? throw new ReviewProbe() : x + y).ToArray().Length));
        Value("pool-leftjoin-throw", Pooled(pool, () => a.LeftJoin(b, x => x, y => y, (x, y) => x == 14 ? throw new ReviewProbe() : x + y).ToArray().Length));
        Value("pool-rightjoin-throw", Pooled(pool, () => a.RightJoin(b, x => x, y => y, (x, y) => y == 2 ? throw new ReviewProbe() : x + y).ToArray().Length));
        Value("pool-groupjoin-throw", Pooled(pool, () => a.GroupJoin(b, x => x, y => y, (x, ys) => x == 14 ? throw new ReviewProbe() : x).ToArray().Length));
        Value("pool-groupby-success", Pooled(pool, () => string.Join(",", a.GroupBy(x => x % 3).Select(g => g.Key).ToArray())));
        Value("pool-groupby-throw", Pooled(pool, () => a.GroupBy(x => x % 3).Select(g => g.Key == 2 ? throw new ReviewProbe() : g.Key).ToArray().Length));
        Value("pool-groupby-key-throw", Pooled(pool, () => a.GroupBy(x => x == 14 ? throw new ReviewProbe() : x).Select(g => g.Key).ToArray().Length)); // the key selector throws on the last element, after groups exist
    }

    static IEnumerable<int> Deferred17(IEnumerable<int> outer, IEnumerable<int> inner) => outer.Join(inner, x => x, y => y, (x, y) => x + y); // fallback
}
