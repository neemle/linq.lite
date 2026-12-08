using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Differential cases for the set, key-selection, ordering, type-filter and partition families (batch 9). Every case prints its result and the observable
// trace (enumerator creation, MoveNext and dispose order of traced sources, comparer calls); Baseline and Soft must print the same lines.




















// Generic enumerator yields 7, non-generic enumerator yields 99 (Cast and OfType must read what the BCL reads: the runtime IEnumerable<int>).
internal sealed class SplitNonGeneric : IEnumerable<int>
{
    public IEnumerator<int> GetEnumerator() { yield return 7; }
    IEnumerator IEnumerable.GetEnumerator() { yield return 99; }
}







internal static partial class Program
{

    static void Attempt(string name, Func<object> action) { try { Console.WriteLine(name + ":" + Convert.ToString(action(), System.Globalization.CultureInfo.InvariantCulture)); } catch (InvalidOperationException) { Console.WriteLine(name + ":InvalidOperationException"); } }
    static T MinOf<T>(T[] source) => source.MinBy(x => 1);
    static T MaxOf<T>(T[] source) => source.MaxBy(x => 1);











    [CorpusEntry] static void Families()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 5, 4, 4, 9 };
        int[] empty = Array.Empty<int>();
        string[] words = { "b", null, "a", "b", null, "c" };
        Item[] items = { new Item("a", 1, 2), new Item("b", 0, 3), new Item("c", 1, 2), new Item("d", 0, 3), new Item("e", 2, 1) };
        IEqualityComparer<int> trace = new TraceComparer();
        IEqualityComparer<int> none = null;
        IEqualityComparer<string> ignoreCase = StringComparer.OrdinalIgnoreCase;
        // Distinct comparer overloads and DistinctBy
        Line("distinct-comparer", a.Distinct(trace).ToArray()); Value("distinct-comparer-log", FamilyLog.Take());
        Line("distinct-null-comparer", a.Distinct(none).ToArray());
        Line("distinct-comparer-select", a.Distinct(trace).Select(x => x * 2).ToArray()); Value("distinct-comparer-select-log", FamilyLog.Take());
        Line("distinctby", items.DistinctBy(x => x.Group).Select(x => x.Name).ToArray());
        Line("distinctby-where", items.Where(x => x.Value > 1).DistinctBy(x => x.Value).Select(x => x.Name).ToList());
        Line("distinctby-strings", words.DistinctBy(x => x).ToArray());
        Line("distinctby-empty", empty.DistinctBy(x => x).ToArray());
        Line("distinctby-comparer", a.DistinctBy(x => x, trace).ToArray()); Value("distinctby-comparer-log", FamilyLog.Take());
        ErrorP("distinctby-null-source", () => ((int[])null).DistinctBy(x => x).ToArray());
        Value("distinctby-count", items.DistinctBy(x => x.Group).Count());
        Value("distinctby-first", items.DistinctBy(x => x.Group).First().Name);
        // Intersect, Except and the By forms: the second sequence is consumed on the first MoveNext, before the first sequence is enumerated
        IEnumerable<int> first = new TracedSource<int>("first", 4, 1, 3, 1, 2, 4);
        IEnumerable<int> second = new TracedSource<int>("second", 1, 5, 4, 4);
        Line("intersect", a.Intersect(b).ToArray());
        Line("intersect-traced", first.Intersect(second).ToArray()); Value("intersect-traced-log", FamilyLog.Take());
        Line("except", a.Except(b).ToArray());
        Line("except-traced", first.Except(second).ToArray()); Value("except-traced-log", FamilyLog.Take());
        Line("intersect-empty-second", a.Intersect(empty).ToArray());
        Line("except-empty-second", a.Except(empty).ToArray());
        Line("intersect-select", a.Where(x => x > 1).Intersect(b).Select(x => x * 3).ToArray());
        Line("except-select", a.Except(b).Select(x => x * 3).ToList());
        Line("intersect-comparer", a.Intersect(b, trace).ToArray()); Value("intersect-comparer-log", FamilyLog.Take());
        Line("except-comparer", a.Except(b, trace).ToArray()); Value("except-comparer-log", FamilyLog.Take());
        Value("intersect-any", first.Intersect(second).Any()); Value("intersect-any-log", FamilyLog.Take());
        Value("except-count", a.Except(b).Count());
        Line("intersectby", items.IntersectBy(b, x => x.Value + 1).Select(x => x.Name).ToArray());
        Line("exceptby", items.ExceptBy(b, x => x.Value + 1).Select(x => x.Name).ToArray());
        Line("exceptby-traced", items.ExceptBy(second, x => x.Value + 1).Select(x => x.Name).ToArray()); Value("exceptby-traced-log", FamilyLog.Take());
        int[] missing = null;
        ErrorP("intersect-null-second", () => a.Intersect(missing).ToArray());
        ErrorP("except-null-source", () => ((int[])null).Except(b).ToArray());
        Line("take-then-intersect", a.Take(0).Intersect(second).ToArray()); Value("take-then-intersect-log", FamilyLog.Take());
        // Union and UnionBy
        Line("union", a.Union(b).ToArray());
        Line("union-list", a.Union(b).ToList());
        Line("union-select", a.Union(b).Select(x => x + 1).ToArray());
        Item[] reversed = items.Reverse().ToArray();
        Line("unionby", items.UnionBy(reversed, x => x.Group).Select(x => x.Name).ToArray());
        Line("union-comparer", a.Union(b, trace).ToArray()); Value("union-comparer-log", FamilyLog.Take());
        ErrorP("concat-null-source", () => ((int[])null).Concat(b).ToArray());
        ErrorP("zip-null-source", () => ((int[])null).Zip(b, (x, y) => x + y).ToArray());
        int[] nullArray = null;
        ErrorP("union-null-second", () => a.Union(nullArray).ToArray());
        Item[] nullItems = null;
        ErrorP("unionby-null-second", () => items.UnionBy(nullItems, x => x.Group).ToArray());
        ErrorP("exceptby-null-second", () => items.ExceptBy(nullArray, x => x.Group).ToArray());
        // MinBy and MaxBy
        Value("minby", items.MinBy(x => x.Value).Name);
        Value("maxby", items.MaxBy(x => x.Value).Name);
        Value("minby-group", items.MinBy(x => x.Group).Name);
        Value("maxby-group", items.MaxBy(x => x.Group).Name);
        Value("minby-where", items.Where(x => x.Value > 1).MinBy(x => x.Group).Name);
        Value("minby-empty-reference", items.Where(x => x.Value > 100).MinBy(x => x.Group) == null);
        Error("minby-empty-value", () => empty.MinBy(x => x));
        Error("maxby-empty-value", () => empty.MaxBy(x => x));
        Value("maxby-ints", a.MaxBy(x => x % 4));
        ErrorP("minby-null-source", () => ((Item[])null).MinBy(x => x.Value));
        Value("minby-comparer", items.MinBy(x => x.Name, StringComparer.Ordinal).Name);
        // Order and OrderDescending
        Line("order", a.Order().ToArray());
        Line("order-descending", a.OrderDescending().ToArray());
        Line("order-strings", words.Where(x => x != null).Order().ToArray());
        Line("order-select", a.Order().Select(x => x * 2).ToList());
        Line("order-empty", empty.Order().ToArray());
        ErrorP("order-null", () => ((int[])null).Order().ToArray());
        // OfType and Cast over non-generic and object sources
        object[] objects = { 1, "a", 2, null, 3.5, "b", 7 };
        IEnumerable nongeneric = new ArrayList { 1, 2, 3 };
        IEnumerable mixed = new ArrayList { 1, "x", 2 };
        Line("oftype-int", objects.OfType<int>().ToArray());
        Line("oftype-string", objects.OfType<string>().ToArray());
        Line("oftype-nongeneric", mixed.OfType<int>().ToArray());
        Line("oftype-select", objects.OfType<int>().Select(x => x * 2).ToArray());
        Line("cast-nongeneric", nongeneric.Cast<int>().ToArray());
        Line("cast-select", nongeneric.Cast<int>().Select(x => x + 1).ToList());
        Error("cast-invalid", () => mixed.Cast<int>().ToArray());
        object[] texts = { "a", null, "b" };
        Line("cast-reference", texts.Cast<string>().ToArray());
        Line("cast-where-after", texts.Cast<string>().Where(x => x != null).ToArray());
        ErrorP("oftype-null-source", () => ((IEnumerable)null).OfType<int>().ToArray());
        Value("oftype-count", objects.OfType<int>().Count());
        // SkipLast and TakeLast
        IEnumerable<int> traced = new TracedSource<int>("t", 1, 2, 3, 4, 5);
        Line("skiplast", a.SkipLast(2).ToArray());
        Line("skiplast-zero", a.SkipLast(0).ToArray());
        Line("skiplast-negative", a.SkipLast(-3).ToArray());
        Line("skiplast-all", a.SkipLast(100).ToArray());
        Line("skiplast-select", a.SkipLast(1).Select(x => x * 2).ToList());
        Line("skiplast-where", a.Where(x => x > 1).SkipLast(2).ToArray());
        Line("skiplast-traced", traced.SkipLast(2).ToArray()); Value("skiplast-traced-log", FamilyLog.Take());
        Line("takelast", a.TakeLast(2).ToArray());
        Line("takelast-zero", a.TakeLast(0).ToArray());
        Line("takelast-negative", a.TakeLast(-1).ToArray());
        Line("takelast-all", a.TakeLast(100).ToArray());
        Line("takelast-where", a.Where(x => x > 1).TakeLast(2).ToArray());
        Line("takelast-select", a.Select(x => x * 2).TakeLast(3).ToList());
        Line("takelast-traced", traced.TakeLast(2).ToArray()); Value("takelast-traced-log", FamilyLog.Take());
        Line("takelast-then-select", a.TakeLast(3).Select(x => x * 2).ToArray());
        ErrorP("takelast-null", () => ((int[])null).TakeLast(1).ToArray());
        // Early exits, disposal and call order through the new streaming operators
        IEnumerable<int> early = new TracedSource<int>("early", 1, 2, 3, 4, 5, 6);
        Line("distinctby-take-traced", early.DistinctBy(x => x % 3).Take(2).ToArray()); Value("distinctby-take-traced-log", FamilyLog.Take());
        Value("intersect-first-traced", early.Intersect(second).First()); Value("intersect-first-traced-log", FamilyLog.Take());
        Value("except-any-traced", early.Except(second).Any(x => x > 2)); Value("except-any-traced-log", FamilyLog.Take());
        Line("skiplast-take-traced", early.SkipLast(1).Take(2).ToArray()); Value("skiplast-take-traced-log", FamilyLog.Take());
        Value("skiplast-first-traced", early.SkipLast(2).First()); Value("skiplast-first-traced-log", FamilyLog.Take());
        Line("order-where-select", a.Where(x => x > 1).Order().Select(x => x * 2).ToArray());
        Line("distinct-ordinal-ignore-case", words.Distinct(ignoreCase).ToArray());
        object[] withNull = { 1, null };
        Error("cast-null-value", () => withNull.Cast<int>().ToArray());
        Line("oftype-null-skipped", withNull.OfType<int>().ToArray());
    }

    [CorpusEntry] static void Families_2()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 5, 4, 4, 9 };
        int[] empty = Array.Empty<int>();
        string[] words = { "b", null, "a", "b", null, "c" };
        Item[] items = { new Item("a", 1, 2), new Item("b", 0, 3), new Item("c", 1, 2), new Item("d", 0, 3), new Item("e", 2, 1) };
        IEqualityComparer<int> trace = new TraceComparer();
        IEqualityComparer<int> none = null;
        IEqualityComparer<string> ignoreCase = StringComparer.OrdinalIgnoreCase;
        IEnumerable<int> first = new TracedSource<int>("first", 4, 1, 3, 1, 2, 4);
        IEnumerable<int> second = new TracedSource<int>("second", 1, 5, 4, 4);
        int[] missing = null;
        Item[] reversed = items.Reverse().ToArray();
        int[] nullArray = null;
        Item[] nullItems = null;
        object[] objects = { 1, "a", 2, null, 3.5, "b", 7 };
        IEnumerable nongeneric = new ArrayList { 1, 2, 3 };
        IEnumerable mixed = new ArrayList { 1, "x", 2 };
        object[] texts = { "a", null, "b" };
        IEnumerable<int> traced = new TracedSource<int>("t", 1, 2, 3, 4, 5);
        IEnumerable<int> early = new TracedSource<int>("early", 1, 2, 3, 4, 5, 6);
        object[] withNull = { 1, null };
        // Round 3 (section 803): set-stage evaluation order, runtime generic MinBy/MaxBy, selector and comparer call traces
        Line("except-take0", a.Except(second).Take(0).ToArray()); Value("except-take0-log", FamilyLog.Take());
        Line("intersect-takelast0", a.Intersect(second).TakeLast(0).ToArray()); Value("intersect-takelast0-log", FamilyLog.Take());
        Line("intersect-take0-count", first.Intersect(second).Take(0).Count().ToString()); Value("intersect-take0-count-log", FamilyLog.Take());
        IEnumerable<int> inner = new TracedSource<int>("inner", 1, 4);
        IEnumerable<int> outer = new TracedSource<int>("outer", 2, 3);
        Line("two-set-stages", first.Intersect(inner).Except(outer).ToArray()); Value("two-set-stages-log", FamilyLog.Take());
        Line("two-set-stages-by", items.IntersectBy(inner, x => x.Value + 1).ExceptBy(outer, x => x.Group + 1).Select(x => x.Name).ToArray()); Value("two-set-stages-by-log", FamilyLog.Take());
        int[] noSecond = null;
        ErrorP("union-null-takelast0", () => a.Union(noSecond).TakeLast(0).ToArray());
        ErrorP("intersect-null-then-except-null", () => a.Intersect(noSecond).Except(noSecond).ToArray());
        IEnumerable splitStatic = new SplitNonGeneric();
        Value("cast-split-first", splitStatic.Cast<int>().First());
        Value("oftype-split-first", splitStatic.OfType<int>().First());
        Attempt("generic-minby-string-empty", () => MinOf(new string[0]) == null);
        Attempt("generic-maxby-nullable-empty", () => MaxOf(new int?[0]) == null);
        Error("generic-minby-int-empty", () => MinOf(new int[0]));
        Value("generic-minby-int", MinOf(new[] { 5, 3 }));
        Value("generic-maxby-string", MaxOf(new[] { "x", "y" }));
        // Mutant killers: comparers on the By forms, key selector call order, SkipLast(0) streaming, Order ties
        Item[] reversedItems = items.Reverse().ToArray();
        Line("unionby-comparer", items.UnionBy(reversedItems, x => x.Group, trace).Select(x => x.Name).ToArray()); Value("unionby-comparer-log", FamilyLog.Take());
        Line("intersectby-comparer", items.IntersectBy(b, x => x.Value + 1, trace).Select(x => x.Name).ToArray()); Value("intersectby-comparer-log", FamilyLog.Take());
        Line("exceptby-comparer", items.ExceptBy(b, x => x.Value + 1, trace).Select(x => x.Name).ToArray()); Value("exceptby-comparer-log", FamilyLog.Take());
        Line("distinctby-selector-trace", items.DistinctBy(x => { FamilyLog.Log.Add("key" + x.Name); return x.Group; }).Select(x => { FamilyLog.Log.Add("sel" + x.Name); return x.Name; }).ToArray()); Value("distinctby-selector-trace-log", FamilyLog.Take());
        Line("skiplast-zero-traced", early.SkipLast(0).ToArray()); Value("skiplast-zero-traced-log", FamilyLog.Take());
        Line("skiplast-one-traced", early.SkipLast(1).ToArray()); Value("skiplast-one-traced-log", FamilyLog.Take());
        Line("skiplast-zero-where", a.Where(x => x > 1).SkipLast(0).ToArray());
        Line("skiplast-negative-traced-select", early.SkipLast(-2).Select(x => x * 2).ToArray()); Value("skiplast-negative-traced-select-log", FamilyLog.Take());
        double[] zeros = { 0.0, -0.0, -0.0, 3.0, 0.0, 0.0, -1.0 };
        Line("order-signed-zeros", zeros.Order().Select(x => 1 / x).ToArray());
        Line("order-descending-signed-zeros", zeros.OrderDescending().Select(x => 1 / x).ToArray());
        // SkipLast and TakeLast after Select, Distinct comparer over a HashSet source, empty windows into a list
        List<string> projected = new();
        string skipLastSelect;
        try { skipLastSelect = string.Join(",", new[] { 1, 2 }.Select(x => { projected.Add("p" + x); if (x == 2) throw new ReviewProbe(); return x; }).SkipLast(1).ToArray()); }
        catch (ReviewProbe) { skipLastSelect = "ReviewProbe"; }
        Value("select-skiplast", skipLastSelect + "|" + string.Join(",", projected));
        projected.Clear();
        Line("select-takelast", new[] { 1, 2, 3 }.Select(x => { projected.Add("p" + x); return x * 2; }).TakeLast(1).ToArray()); Value("select-takelast-log", string.Join(",", projected));
        HashSet<int> hashed = new(a, trace);
        FamilyLog.Take();
        Value("hashset-distinct-count", hashed.Distinct(trace).Count()); Value("hashset-distinct-count-log", FamilyLog.Take());
        Line("hashset-distinct-toarray", hashed.Distinct(trace).ToArray()); Value("hashset-distinct-toarray-log", FamilyLog.Take());
        Line("hashset-distinct-tolist", hashed.Distinct(trace).ToList()); Value("hashset-distinct-tolist-log", FamilyLog.Take());
        int huge = int.MaxValue;
        Line("skiplast-all-tolist", a.SkipLast(huge).ToList());
        Line("skiplast-some-tolist", a.SkipLast(2).ToList());
        Line("takelast-some-tolist", a.TakeLast(2).ToList());
        Line("takelast-zero-tolist", a.TakeLast(0).ToList());
        // Round 4: every exit of a generated query returns what it rented from the pool exactly once (NFR-003)
        using var pool = new PoolWatch();
        pool.Begin(); var probeBuffer = System.Buffers.ArrayPool<int>.Shared.Rent(16); System.Buffers.ArrayPool<int>.Shared.Return(probeBuffer); pool.End();
        Value("pool-listener-live", pool.Rents == 1 && pool.Returns == 1);
        Value("pool-orderby-any-early", Pooled(pool, () => a.OrderBy(x => x).Any(x => x == 1)));
        Value("pool-orderby-any-none", Pooled(pool, () => a.OrderBy(x => x).Any(x => x == 99)));
        Value("pool-order-any-early", Pooled(pool, () => a.Order().Any(x => x == 2)));
        Value("pool-orderby-count-predicate", Pooled(pool, () => a.OrderBy(x => x).Count(x => x > 2)));
        Value("pool-orderby-take", Pooled(pool, () => string.Join(",", a.OrderBy(x => x).Take(2).ToArray())));
        Value("pool-orderby-select-throw", Pooled(pool, () => a.OrderBy(x => x).Select(x => x == 3 ? throw new ReviewProbe() : x).ToArray().Length));
        Value("pool-orderby-where-throw-any", Pooled(pool, () => a.OrderBy(x => x).Where(x => x == 3 ? throw new ReviewProbe() : true).Any()));
        Value("pool-orderby-key-throw", Pooled(pool, () => a.OrderBy(x => x == 14 ? throw new ReviewProbe() : x).ToArray().Length));
        Value("pool-thenby-key-throw", Pooled(pool, () => items.OrderBy(x => x.Group).ThenBy(x => x.Value == 1 ? throw new ReviewProbe() : x.Value).ToArray().Length));
        Value("pool-thenby-success", Pooled(pool, () => string.Join(",", items.OrderBy(x => x.Group).ThenByDescending(x => x.Value).Select(x => x.Name).ToArray())));
        Value("pool-orderby-prefix-throw", Pooled(pool, () => a.Where(x => x == 3 ? throw new ReviewProbe() : true).OrderBy(x => x).ToArray().Length));
        Value("pool-reverse-select", Pooled(pool, () => string.Join(",", a.Reverse().Select(x => x + 1).ToArray())));
        // Append, Prepend, DefaultIfEmpty and Chunk directly before ToArray/ToList (compiled); anywhere else they stay on the BCL
        IEnumerable<int> tailTraced = new TracedSource<int>("tail", 1, 2, 3, 4, 5);
        Line("tail-append", a.Append(9).ToArray());
        Line("tail-prepend", a.Prepend(9).ToArray());
        Line("tail-append-prepend-run", a.Where(x => x > 1).Append(9).Prepend(8).Append(7).Prepend(6).ToList());
        Line("tail-append-select", a.Select(x => x * 2).Append(-1).ToArray());
        Line("tail-append-empty", empty.Append(5).ToArray());
        Line("tail-prepend-take", a.Take(2).Prepend(0).ToArray());
        Line("tail-append-traced", tailTraced.Where(x => x > 2).Append(0).ToArray()); Value("tail-append-traced-log", FamilyLog.Take());
        Line("tail-prepend-after-set", a.Except(b).Prepend(100).ToArray());
        ErrorP("tail-append-null", () => ((int[])null).Append(1).ToArray());
        ErrorP("tail-prepend-null", () => ((IEnumerable<int>)null).Prepend(1).ToList());
        int fill = 42;
        Line("tail-defaultifempty-empty", empty.DefaultIfEmpty().ToArray());
        Line("tail-defaultifempty-value", empty.DefaultIfEmpty(fill).ToList());
        Line("tail-defaultifempty-filtered", a.Where(x => x > 100).DefaultIfEmpty(fill).ToArray());
        Line("tail-defaultifempty-nonempty", a.Where(x => x > 3).DefaultIfEmpty(fill).ToArray());
        Line("tail-defaultifempty-take0", a.Take(0).DefaultIfEmpty(fill).ToArray());
        Line("tail-defaultifempty-reference", words.Where(x => x == "zz").DefaultIfEmpty().Select(x => x ?? "<null>").ToArray());
        Line("tail-defaultifempty-traced", tailTraced.Where(x => x > 9).DefaultIfEmpty(-1).ToArray()); Value("tail-defaultifempty-traced-log", FamilyLog.Take());
        ErrorP("tail-defaultifempty-null", () => ((int[])null).DefaultIfEmpty().ToArray());
        int[][] chunks3 = a.Chunk(3).ToArray();
        Line("tail-chunk-3", chunks3.Select(c => string.Join("+", c)));
        Line("tail-chunk-exact", a.Take(6).Chunk(3).ToArray().Select(c => string.Join("+", c)));
        Line("tail-chunk-1", a.Chunk(1).ToList().Select(c => string.Join("+", c)));
        Line("tail-chunk-large", a.Chunk(100).ToArray().Select(c => string.Join("+", c)));
        Line("tail-chunk-5-grow", Enumerable.Range(0, 23).ToArray().Chunk(10).ToArray().Select(c => c.Length.ToString()));
        Line("tail-chunk-empty", empty.Chunk(3).ToArray().Select(c => string.Join("+", c)));
        Line("tail-chunk-where", a.Where(x => x > 1).Chunk(2).ToArray().Select(c => string.Join("+", c)));
        Line("tail-chunk-traced", tailTraced.Chunk(2).ToArray().Select(c => string.Join("+", c))); Value("tail-chunk-traced-log", FamilyLog.Take());
        int zeroSize = 0;
        ErrorP("tail-chunk-zero", () => a.Chunk(zeroSize).ToArray());
        ErrorP("tail-chunk-negative", () => a.Chunk(-1).ToArray());
        ErrorP("tail-chunk-null", () => ((int[])null).Chunk(2).ToArray());
        Value("tail-chunk-identity", chunks3[0] != chunks3[1]);
        // Generators are sources, not operators (Enumerable.Range used to crash the host when it was the base of a chain)
        Line("range-select-toarray", Enumerable.Range(1, 6).Select(y => y * 2).ToArray());
        Line("range-where-tolist", Enumerable.Range(0, 10).Where(y => y % 3 == 0).ToList());
        Line("repeat-take-toarray", Enumerable.Repeat(7, 5).Where(y => y > 0).ToArray());
        foreach (var rangeValue in Enumerable.Range(1, 4).Where(y => y > 2).Select(y => y + 100)) Console.WriteLine("range-foreach:" + rangeValue);
        Value("empty-count", Enumerable.Empty<int>().Select(y => y).Count());
        // Round 5 (section 803, batch 11): jumps after validations, prepends before the empty jump, array and interface Reverse, survivors
        Line("zero-take-prepend", a.Take(0).Prepend(2).ToArray());
        Line("zero-take-append-prepend-run", a.OrderBy(x => x).Take(0).Append(1).Prepend(2).Append(3).ToList());
        Line("zero-take-defaultifempty", a.Take(0).DefaultIfEmpty(5).ToArray());
        Line("zero-take-chunk", a.Take(0).Chunk(3).ToArray().Select(c => string.Join("+", c)));
        int zeroChunk = 0;
        ErrorP("zero-take-chunk-zero", () => a.Take(0).Chunk(zeroChunk).ToArray());
        ErrorP("zero-take-chunk-negative", () => a.Take(0).Chunk(-1).ToList());
        ErrorP("zero-take-chunk-null-source", () => ((int[])null).Take(0).Chunk(zeroChunk).ToArray());
        int hugeSize = int.MaxValue;
        int bigSize = 1 << 20;
        Line("chunk-huge-size-streamed", a.Where(x => x > 0).Chunk(hugeSize).ToArray().Select(c => string.Join("+", c)));
        Line("chunk-large-size-traced", early.Chunk(bigSize).ToArray().Select(c => string.Join("+", c))); Value("chunk-large-size-traced-log", FamilyLog.Take());
        Line("chunk-huge-size", a.Chunk(hugeSize).ToArray().Select(c => string.Join("+", c)));
        Line("chunk-grow-mid-throw-free", a.Select(x => x + 1).Chunk(5).ToArray().Select(c => string.Join("+", c)));
        Value("partial-chunk-throw", Pooled(pool, () => a.Select(x => x == 3 ? throw new ReviewProbe() : x).Chunk(2).ToArray().Length));
        Line("distinct-list-order", words.Distinct().ToList());
        Line("distinct-list-order-ints", a.Distinct().ToList());
        Line("distinct-list-comparer-order", a.Distinct(trace).ToList()); Value("distinct-list-comparer-order-log", FamilyLog.Take());
        long[] longs = { 1, 2 };
        Line("conversion-append", longs.Append(7).ToArray());
        Line("conversion-prepend", longs.Prepend(7).ToList());
        Line("conversion-defaultifempty", longs.Where(x => x > 5).DefaultIfEmpty(3).ToArray());
        double[] doubles = { 0.5 };
        Line("conversion-defaultifempty-double", doubles.Where(x => x > 5).DefaultIfEmpty(1).ToArray());
        IEnumerable<object> objectSequence = new object[] { 1, "a" };
        Line("conversion-prepend-object", objectSequence.Prepend("first").ToArray());
        Line("repeat-generic", Enumerable.Repeat((IEnumerable<int>)a, 2).SelectMany(x => x).ToArray());
        Line("repeat-array-payload", Enumerable.Repeat(b, 2).Select(x => x.Length).ToArray());
        Line("reverse-array-extension", a.Reverse());
        Line("reverse-array-static", Enumerable.Reverse(a));
        Line("reverse-interface", ((IEnumerable<int>)a).Reverse());
        Line("reverse-interface-static", Enumerable.Reverse((IEnumerable<int>)a));
        Line("reverse-array-select", a.Reverse().Select(x => x * 2).ToArray());
        Line("reverse-interface-select", ((IEnumerable<int>)a).Reverse().Select(x => x + 1).ToList());
    }

    [CorpusEntry] static void Families_3()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 5, 4, 4, 9 };
        int[] empty = Array.Empty<int>();
        string[] words = { "b", null, "a", "b", null, "c" };
        Item[] items = { new Item("a", 1, 2), new Item("b", 0, 3), new Item("c", 1, 2), new Item("d", 0, 3), new Item("e", 2, 1) };
        IEqualityComparer<int> trace = new TraceComparer();
        IEqualityComparer<int> none = null;
        IEqualityComparer<string> ignoreCase = StringComparer.OrdinalIgnoreCase;
        IEnumerable<int> first = new TracedSource<int>("first", 4, 1, 3, 1, 2, 4);
        IEnumerable<int> second = new TracedSource<int>("second", 1, 5, 4, 4);
        int[] missing = null;
        Item[] reversed = items.Reverse().ToArray();
        int[] nullArray = null;
        Item[] nullItems = null;
        object[] objects = { 1, "a", 2, null, 3.5, "b", 7 };
        IEnumerable nongeneric = new ArrayList { 1, 2, 3 };
        IEnumerable mixed = new ArrayList { 1, "x", 2 };
        object[] texts = { "a", null, "b" };
        IEnumerable<int> traced = new TracedSource<int>("t", 1, 2, 3, 4, 5);
        IEnumerable<int> early = new TracedSource<int>("early", 1, 2, 3, 4, 5, 6);
        object[] withNull = { 1, null };
        IEnumerable<int> inner = new TracedSource<int>("inner", 1, 4);
        IEnumerable<int> outer = new TracedSource<int>("outer", 2, 3);
        int[] noSecond = null;
        IEnumerable splitStatic = new SplitNonGeneric();
        Item[] reversedItems = items.Reverse().ToArray();
        double[] zeros = { 0.0, -0.0, -0.0, 3.0, 0.0, 0.0, -1.0 };
        List<string> projected = new();
        string skipLastSelect;
        try { skipLastSelect = string.Join(",", new[] { 1, 2 }.Select(x => { projected.Add("p" + x); if (x == 2) throw new ReviewProbe(); return x; }).SkipLast(1).ToArray()); }
        catch (ReviewProbe) { skipLastSelect = "ReviewProbe"; }
        projected.Clear();
        HashSet<int> hashed = new(a, trace);
        FamilyLog.Take();
        int huge = int.MaxValue;
        using var pool = new PoolWatch();
        pool.Begin(); var probeBuffer = System.Buffers.ArrayPool<int>.Shared.Rent(16); System.Buffers.ArrayPool<int>.Shared.Return(probeBuffer); pool.End();
        IEnumerable<int> tailTraced = new TracedSource<int>("tail", 1, 2, 3, 4, 5);
        int fill = 42;
        int[][] chunks3 = a.Chunk(3).ToArray();
        int zeroSize = 0;
        foreach (var rangeValue in Enumerable.Range(1, 4).Where(y => y > 2).Select(y => y + 100)) Console.WriteLine("range-foreach:" + rangeValue);
        int zeroChunk = 0;
        int hugeSize = int.MaxValue;
        int bigSize = 1 << 20;
        long[] longs = { 1, 2 };
        double[] doubles = { 0.5 };
        IEnumerable<object> objectSequence = new object[] { 1, "a" };
        // Shapes that stay on the BCL (documented fallbacks): re-entering the loop after the source ended, or index/range arguments
        Line("append", a.Append(9).ToArray());
        Line("prepend", a.Prepend(9).Select(x => x + 1).ToArray());
        Line("defaultifempty", empty.DefaultIfEmpty(7).ToArray());
        Line("defaultifempty-nonempty", a.DefaultIfEmpty().ToArray());
        Line("chunk", a.Chunk(3).Select(c => c.Length).ToArray());
        Value("elementat-index", a.ElementAt(^1));
        Line("take-range", a.Take(1..3).ToArray());
        // Round 6 (batch 13): array-valued elements, hoisted conversions, ICollection tails, pooled keys
        int[][] jag = { new[] { 3, 1 }, new[] { 2 }, new[] { 3, 1 }, Array.Empty<int>() };
        Value("jagged-chunk-array", Show(jag.Chunk(2).ToArray()));
        Value("jagged-chunk-list", Show(jag.Chunk(3).ToList()));
        Value("jagged-chunk-where", Show(jag.Where(r => r.Length > 0).Chunk(2).ToArray()));
        Value("jagged-takelast", Show(jag.TakeLast(2).ToArray()));
        Value("jagged-skiplast", Show(jag.SkipLast(1).ToList()));
        Value("jagged-orderby", Show(jag.OrderBy(r => r.Length).ToArray()));
        Value("jagged-reverse", Show(jag.Reverse().ToArray()));
        Value("jagged-distinct", Show(jag.Distinct().ToArray()));
        int[][,] grids = { new int[1, 1], new int[2, 2], new int[1, 3] };
        Value("grid-chunk-array", Show(grids.Chunk(2).ToArray()));
        Value("grid-chunk-where", Show(grids.Where(g => g.Length > 1).Chunk(2).ToList()));
        var countedTake = new CountedInt(2);
        CountedInt.Calls = 0;
        ErrorP("conversion-arg-null-source", () => ((int[])null).Where(x => x > 0).Take(countedTake).ToArray()); Value("conversion-arg-null-source-calls", CountedInt.Calls);
        CountedInt.Calls = 0;
        Line("conversion-arg-ok", a.Where(x => x > 0).Take(countedTake).ToArray()); Value("conversion-arg-ok-calls", CountedInt.Calls);
        var traced4 = new TracedCollection<int>("c", 4, 1, 3);
        var tracedNone = new TracedCollection<int>("e");
        Line("collection-append", traced4.Append(9).ToArray()); Value("collection-append-log", FamilyLog.Take());
        Line("collection-prepend", traced4.Prepend(9).ToList()); Value("collection-prepend-log", FamilyLog.Take());
        Line("collection-defaultifempty", traced4.DefaultIfEmpty(5).ToArray()); Value("collection-defaultifempty-log", FamilyLog.Take());
        Line("collection-defaultifempty-empty", tracedNone.DefaultIfEmpty(5).ToList()); Value("collection-defaultifempty-empty-log", FamilyLog.Take());
        Line("collection-chunk", traced4.Chunk(2).ToArray().Select(c => string.Join("+", c))); Value("collection-chunk-log", FamilyLog.Take());
        Line("collection-select-append", traced4.Select(x => x + 1).Append(9).ToArray()); Value("collection-select-append-log", FamilyLog.Take());
        Line("collection-interface-append", ((IEnumerable<int>)traced4).Append(9).ToArray()); Value("collection-interface-append-log", FamilyLog.Take());
        Line("collection-where-append", traced4.Where(x => x > 1).Append(9).ToArray()); Value("collection-where-append-log", FamilyLog.Take());
        Line("collection-append-prepend-run", traced4.Append(8).Prepend(9).ToArray()); Value("collection-append-prepend-run-log", FamilyLog.Take());
        var tracedList = new TracedList<int>("l", 4, 1, 3, 8);
        Line("list-append", tracedList.Append(9).ToArray()); Value("list-append-log", FamilyLog.Take());
        Line("list-select-append", tracedList.Select(x => x + 1).Append(9).ToArray()); Value("list-select-append-log", FamilyLog.Take());
        Line("list-skip-prepend", tracedList.Skip(1).Prepend(9).ToList()); Value("list-skip-prepend-log", FamilyLog.Take());
        Line("list-take-defaultifempty", tracedList.Take(2).DefaultIfEmpty(5).ToArray()); Value("list-take-defaultifempty-log", FamilyLog.Take());
        Line("list-chunk", tracedList.Chunk(3).ToList().Select(c => string.Join("+", c))); Value("list-chunk-log", FamilyLog.Take());
        Line("list-where-append", tracedList.Where(x => x > 1).Append(9).ToArray()); Value("list-where-append-log", FamilyLog.Take());
        short[] keyShorts = { 5, 1, 4, 9, 2 };
        Value("keys-cleared-after-throw", RentedKeysAfterThrow(keyShorts));
        // Spec operators the corpus had no row for (conformance matrix, batch 13). They stay on the BCL (or are outside the planner); the rows pin that they run and print the same.
        int enumeratedCount;
        Value("trygetnonenumeratedcount", a.TryGetNonEnumeratedCount(out enumeratedCount) + ":" + enumeratedCount);
        Line("aggregateby", a.AggregateBy(x => x % 2, 0, (acc, x) => acc + x).OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("countby", a.CountBy(x => x % 2).OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value).ToArray());
        Value("singleordefault", new[] { 7 }.SingleOrDefault());
        Value("singleordefault-predicate", a.SingleOrDefault(x => x == 3));
        Value("shuffle-count", a.Shuffle().Count());
        Line("tolookup", a.ToLookup(x => x % 2).OrderBy(g => g.Key).Select(g => g.Key + ":" + string.Join("+", g)).ToArray());
        Line("groupjoin", a.GroupJoin(b, x => x, y => y, (x, ys) => x + ":" + ys.Count()).ToArray());
        Line("leftjoin", a.LeftJoin(b, x => x, y => y, (x, y) => x * 100 + y).ToArray());
        Line("rightjoin", b.RightJoin(a, x => x, y => y, (x, y) => x * 100 + y).ToArray());
        Line("asenumerable", a.AsEnumerable().Where(x => x > 1).ToArray());
        Line("asqueryable", a.AsQueryable().Where(x => x > 1).ToArray());
        Value("sequenceequal", ((IEnumerable<int>)a).SequenceEqual(b));
        Line("plinq-ordered", a.AsParallel().AsOrdered().Select(x => x * 2).AsSequential().ToArray());
        Value("plinq-unordered", a.AsParallel().AsUnordered().Where(x => x > 1).Sum());
        Value("plinq-options", a.AsParallel().WithDegreeOfParallelism(2).WithExecutionMode(ParallelExecutionMode.ForceParallelism).WithMergeOptions(ParallelMergeOptions.FullyBuffered).WithCancellation(System.Threading.CancellationToken.None).Count());
        Value("async-where-select", AsyncCase(a).GetAwaiter().GetResult());
        Func<IEnumerable<int>, int> countGroup = Enumerable.Count;
        Value("method-group-count", countGroup(a));
        Value("local-function", LocalFunctionCase(a));
        Line("query-group-into", from x in a group x by x % 2 into g orderby g.Key select g.Key + ":" + g.Count());
        Line("query-join-into", from x in a join y in b on x equals y into ys select x + ":" + ys.Count());
    }
}
