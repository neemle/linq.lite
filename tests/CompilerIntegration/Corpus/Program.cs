using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
internal record Item(string Name, int Group, int Value);
internal static partial class Program
{
    static void Line<T>(string name, IEnumerable<T> values) => Console.WriteLine(name + ":" + string.Join(",", values));
    static void Value(string name, object value) => Console.WriteLine(name + ":" + Convert.ToString(value, CultureInfo.InvariantCulture));
    static void Error(string name, Action action) { try { action(); Console.WriteLine(name + ":none"); } catch (Exception e) { Console.WriteLine(name + ":" + (e switch { ArgumentNullException => nameof(ArgumentNullException), ArgumentException => nameof(ArgumentException), InvalidOperationException => nameof(InvalidOperationException), OverflowException => nameof(OverflowException), InvalidCastException => nameof(InvalidCastException), NullReferenceException => nameof(NullReferenceException), _ => throw new InvalidOperationException("Unexpected exception", e) })); } }
    static IEnumerable<int> Deferred(List<int> source, int min) => source.Where(x => x > min).Select(x => x * 3);
    static IEnumerable<int> EscapeArray(int[] source, int min) => source.Where(x => x > min).Select(x => x * 3 + 1);
    static IEnumerable<int> EscapeList(List<int> source, int min) { return source.Where(x => x > min).Select(x => x * 2); }
    static IEnumerable<int> EscapeNull() => ((int[])null).Where(x => x > 0).Select(x => x);
    static IEnumerable<int> EscapeIndexed(int[] source) => source.Where((x, i) => i > 0).Select((x, i) => x + i);
    static partial void Extra()
    {
        int[] a = { 4, 1, 3, 1, 2, 4 };
        int[] empty = Array.Empty<int>();
        List<int> list = new List<int>(a);
        IEnumerable<int> enumerable = list;
        string[] strings = { "b", null, "a", "b" };
        Item[] items = { new Item("a", 1, 2), new Item("b", 0, 3), new Item("c", 1, 2), new Item("d", 0, 3) };
        int limit = 2;
        Line("where", a.Where(x => x > limit));
        Line("where-index", a.Where((x, i) => x > i));
        Line("select", a.Select(x => x * 2));
        Line("select-index", a.Select((x, i) => x + i));
        Line("selectmany", a.SelectMany(x => new[] { x, -x }));
        Line("take", a.Take(3));
        Line("skip", a.Skip(2));
        Line("take-negative", a.Take(-1));
        Line("skip-negative", a.Skip(-1));
        Line("ordered", items.OrderBy(x => x.Group).ThenBy(x => x.Value).Select(x => x.Name));
        Line("ordered-desc", items.OrderByDescending(x => x.Group).ThenByDescending(x => x.Value).Select(x => x.Name));
        Line("stable", items.OrderBy(x => x.Value).Select(x => x.Name));
        Line("distinct", a.Distinct());
        Line("reverse", a.Reverse());
        Line("array", enumerable.Where(x => x > 1).ToArray());
        Line("list", enumerable.Select(x => x + 1).ToList());
        Value("first", a.First());
        Value("first-predicate", a.First(x => x > 2));
        Value("first-default", empty.FirstOrDefault());
        Value("single", new[] { 7 }.Single());
        Error("first-empty", () => empty.First());
        Error("single-empty", () => empty.Single());
        Error("single-many", () => a.Single());
        Error("single-predicate-many", () => a.Single(x => x == 1));
        Value("any", a.Any(x => x > 3));
        Value("all", a.All(x => x > 0));
        Value("all-empty", empty.All(x => x > 0));
        Value("count", list.Count(x => x == 1));
        Value("sum", a.Sum()); // fallback
        Value("sum-empty", empty.Sum()); // fallback
        Value("min", a.Min()); // fallback
        Value("max", a.Max()); // fallback
        Value("average", a.Average()); // fallback
        Error("min-empty", () => empty.Min()); // fallback
        Error("max-empty", () => empty.Max()); // fallback
        Error("average-empty", () => empty.Average()); // fallback
        Error("sum-overflow", () => new[] { int.MaxValue, 1 }.Sum()); // fallback
        Value("contains", enumerable.Contains(3));
        Value("missing", a.Contains(99));
        Line("nulls", strings.Where(x => x == null || x == "b").Select(x => x ?? "<null>"));
        Line("anonymous", items.Select(x => new { x.Name, Double = x.Value * 2 }).Where(x => x.Double > 4).Select(x => x.Name));
        Line("nested", a.Where(x => items.Any(y => y.Value == x))); // fallback
        var lazy = Deferred(list, limit); list.Add(8); limit = 10; Line("deferred", lazy);
        int threshold = 2; var captured = list.Where(x => x > threshold); threshold = 3; Line("capture", captured);
        Line("string-order", strings.OrderBy(x => x));
        Value("nullable-sum", new int?[] { null, 2, 3 }.Sum()); // fallback
        Value("nullable-average", new int?[] { null, 2, 4 }.Average()); // fallback
        Value("nullable-min", new int?[] { null, null }.Min() == null); // fallback
        Error("null-source", () => Enumerable.Count((int[])null));
        Error("missing-first", () => a.First(x => x == 99));
        Value("null-first", strings.First() == null);
        Value("nullable-average-empty", new int?[] { null }.Average() == null); // fallback
        Line("distinct-null", strings.Distinct().Select(x => x ?? "<null>"));
        Line("nested-selectmany", items.SelectMany(x => a.Where(y => y == x.Value).Select(y => x.Name + y))); // fallback
        Line("partition-chain", list.Skip(1).Take(3).Reverse());
        Line("concat", a.Concat(new[] { 7, 8 }));
        Line("zip", a.Zip(new[] { 10, 20, 30 }, (x, y) => x + y));
        Line("dictionary", a.Distinct().ToDictionary(x => x, x => x * 2).OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value));
        Line("group", a.GroupBy(x => x % 2).Select(g => g.Key + "=" + g.Count())); // fallback
        Value("aggregate", a.Aggregate(10, (acc, x) => acc + x));
        Line("query", from x in a where x > 1 orderby x descending select x * 2);
        Line("let", from x in a let y = x * 2 where y > 3 select y);
        Line("join", from x in a join y in new[] { 1, 2 } on x equals y select x + y);
        Value("static", Enumerable.Count(Enumerable.Where(a, x => x > 2)));
        Line("double-order", new[] { 2.0, -1.0, 2.0 }.OrderBy(x => x));
        Line("date-order", new[] { new DateTime(2020, 1, 1), new DateTime(2019, 1, 1) }.OrderBy(x => x).Select(x => x.Year));
        Value("long-sum", new long[] { 1, 2, 3 }.Sum()); // fallback
        Value("long-min", new long[] { 1, 2, 3 }.Min()); // fallback
        Value("long-max", new long[] { 1, 2, 3 }.Max()); // fallback
        Value("long-average", new long[] { 1, 2, 3 }.Average()); // fallback
        Value("double-sum", new double[] { 1, 2, 3 }.Sum()); // fallback
        Value("double-min-nan", new double[] { 1, double.NaN, 3 }.Min()); // fallback
        Value("double-max-nan", new double[] { 1, double.NaN, 3 }.Max()); // fallback
        Value("double-average", new double[] { 1, 2, 3 }.Average()); // fallback
        Value("float-sum", new float[] { 1, 2, 3 }.Sum()); // fallback
        Value("float-min", new float[] { 1, 2, 3 }.Min()); // fallback
        Value("float-max", new float[] { 1, 2, 3 }.Max()); // fallback
        Value("float-average", new float[] { 1, 2, 3 }.Average()); // fallback
        Value("decimal-sum", new decimal[] { 1, 2, 3 }.Sum()); // fallback
        Value("decimal-min", new decimal[] { 1, 2, 3 }.Min()); // fallback
        Value("decimal-max", new decimal[] { 1, 2, 3 }.Max()); // fallback
        Value("decimal-average", new decimal[] { 1, 2, 3 }.Average()); // fallback
        Value("nullable-long", new long?[] { null, 1, 2 }.Sum()); // fallback
        Value("nullable-double", new double?[] { null, 1, 2 }.Average()); // fallback
        Value("nullable-float", new float?[] { null, 1, 2 }.Max()); // fallback
        Value("nullable-decimal", new decimal?[] { null, 1, 2 }.Min()); // fallback
        Error("long-overflow", () => new long[] { long.MaxValue, 1 }.Sum()); // fallback
        Error("decimal-overflow", () => new decimal[] { decimal.MaxValue, 1 }.Sum()); // fallback
        Value("empty-double-sum", Array.Empty<double>().Sum()); // fallback
        Error("empty-decimal-average", () => Array.Empty<decimal>().Average()); // fallback
        Line("effects", a.Where(x => { Console.WriteLine("predicate:" + x); return x > 2; }).Select(x => { Console.WriteLine("selector:" + x); return x * 2; }).Take(2));
        string[] keys = { "k1", null, "k2", "k1" };
        Line("join-dup", a.Join(new[] { 4, 4, 1 }, x => x, y => y, (x, y) => x * 10 + y));
        Line("join-empty-inner", from x in a join y in Array.Empty<int>() on x equals y select x);
        Line("join-null-keys", keys.Join(new[] { "k1", null, "k2" }, x => x, y => y, (x, y) => x + "/" + y));
        Line("join-where-after", from x in a join y in new[] { 1, 2, 4 } on x equals y where y > 1 select x + y);
        Line("let-orderby", from x in a let y = x % 3 orderby y descending, x select x + ":" + y);
        Line("let-let", from x in a let y = x * 2 let z = y + 1 where z > 4 select z);
        Line("order-nan", new[] { 2.0, double.NaN, -1.0, 2.0 }.OrderBy(x => x));
        Line("group-sel", a.GroupBy(x => x % 2).Select(g => g.Key + ":" + string.Join(",", g)));
        Value("dictionary-two-step", a.Where(x => x > 1).Distinct().ToDictionary(x => x, x => x + 1).Count);
        Error("dictionary-dup", () => a.ToDictionary(x => x, x => x));
        int n2 = 1; var held = a.Select(x => x + n2); n2 = 100; Line("held-local", held);
        var hashSet = new HashSet<int>(a);
        Value("last", a.Last());
        Value("last-predicate", a.Last(x => x < 4));
        Value("last-default", empty.LastOrDefault());
        Value("last-default-predicate", a.LastOrDefault(x => x > 99));
        Value("last-list", list.Last(x => x % 2 == 0));
        Value("last-hashset", hashSet.Last(x => x > 1));
        Value("last-effects", a.Last(x => { Console.WriteLine("last-probe:" + x); return x == 1; }));
        Value("last-effects-hashset", hashSet.Last(x => { Console.WriteLine("last-probe-set:" + x); return x == 1; }));
        Error("last-empty", () => empty.Last());
        Error("last-missing", () => a.Last(x => x > 99));
        Line("takewhile", a.TakeWhile(x => x > 0 && x < 4 || x == 4));
        Line("skipwhile", a.SkipWhile(x => x > 2));
        Line("takewhile-select", a.Select(x => x * 2).TakeWhile(x => x < 7).Select(x => x + 1));
        Value("takewhile-count", a.TakeWhile(x => x != 3).Count());
        Line("skipwhile-array", a.SkipWhile(x => x != 3).ToArray());
        Line("skipwhile-effects", a.SkipWhile(x => { Console.WriteLine("skip-probe:" + x); return x != 3; }));
        Line("takewhile-effects", a.TakeWhile(x => { Console.WriteLine("take-probe:" + x); return x != 3; }));
        Line("takewhile-then-sort", a.TakeWhile(x => x != 2).OrderBy(x => x).ToArray());
        Line("list-skip-take", list.Skip(1).Take(2).Reverse());
        Line("list-skip-orderby", list.Skip(1).OrderByDescending(x => x));
        Line("list-take-skip-reverse", list.Take(5).Skip(2).Reverse());
        Line("takewhile-sort-effects", a.TakeWhile(x => { Console.WriteLine("tws:" + x); return x != 3; }).OrderBy(x => x).Select(x => x * 10).ToArray());
        Line("skipwhile-sort", a.SkipWhile(x => x > 3).OrderByDescending(x => x).ToList());
        Line("fused-where-select", a.Where(x => x > 1).Select(x => x * 3));
        foreach (var fused in a.Where((x, i) => i != 2).Select((x, i) => x * 10 + i).Where(x => x > 5)) Console.WriteLine("fused:" + fused);
        foreach (var fusedAnon in items.Where(x => x.Group == 1).Select(x => new { x.Name, Twice = x.Value * 2 })) Console.WriteLine("fused-anon:" + fusedAnon.Name + fusedAnon.Twice);
        foreach (var fusedQuery in from x in a where x % 2 == 0 select x + 1) Console.WriteLine("fused-query:" + fusedQuery);
        foreach (var none in empty.Where(x => x > 0).Select(x => x)) Console.WriteLine("fused-none:" + none);
        Error("fused-null-source", () => { foreach (var x in ((int[])null).Where(y => y > 0).Select(y => y)) Console.WriteLine(x); });
        Error("fused-null-predicate", () => { foreach (var x in a.Where((Func<int, bool>)null).Select(y => y)) Console.WriteLine(x); }); // fallback
        Line("escape-array", EscapeArray(a, limit));
        var escapeTwice = EscapeList(list, 1); Line("escape-first", escapeTwice); list.Add(99); Line("escape-second", escapeTwice);
        var escapeEnumerators = EscapeArray(a, 0).GetEnumerator(); var escapeEnumerators2 = EscapeArray(a, 0).GetEnumerator(); escapeEnumerators.MoveNext(); escapeEnumerators.MoveNext(); escapeEnumerators2.MoveNext();
        Value("escape-independent", escapeEnumerators.Current * 100 + escapeEnumerators2.Current);
        Value("escape-count", EscapeArray(a, 1).Count()); // fallback
        Value("escape-skip", EscapeArray(a, 0).Skip(2).First()); // fallback
        Error("escape-null", () => EscapeNull());
        Error("escape-mutate", () => { foreach (var x in EscapeList(list, 0)) list.Add(x); });
        Value("escape-index", EscapeIndexed(a).Sum()); // fallback
        Line("effects-select-skip", a.Select(x => { Console.WriteLine("sel:" + x); return x; }).Skip(1).Take(2)); // fallback
        foreach (var simdLength in new[] { 1, 2, 3, 4, 5, 7, 8, 9, 15, 16, 17, 31, 33, 100 })
        {
            var simdInts = new int[simdLength]; var simdLongs = new long[simdLength];
            for (var i = 0; i < simdLength; i++) { simdInts[i] = (i * 37) % 11 - 5; simdLongs[i] = (i * 53L) % 13 - 6 + (i == simdLength - 1 ? long.MinValue / 2 : 0); }
            Value("simd-min-int-" + simdLength, simdInts.Min()); Value("simd-max-int-" + simdLength, simdInts.Max()); // fallback
            Value("simd-min-long-" + simdLength, simdLongs.Min()); Value("simd-max-long-" + simdLength, simdLongs.Max()); // fallback
            simdInts[simdLength - 1] = int.MinValue; Value("simd-min-tail-" + simdLength, simdInts.Min()); // fallback
            simdInts[0] = int.MaxValue; Value("simd-max-head-" + simdLength, simdInts.Max()); // fallback
        }
        Error("simd-min-empty", () => new int[0].Min()); // fallback
        Error("simd-max-empty-long", () => new long[0].Max()); // fallback
        Line("list-window", list.Skip(1).Take(2).Reverse());
        Line("list-window-skip-beyond", list.Skip(100).Take(2).Reverse());
        Line("list-window-take-skip", list.Take(3).Skip(1).Take(5).Reverse());
        Line("list-window-negative", list.Skip(-3).Take(-1).Reverse());
        Line("array-window", a.Skip(2).Take(100).Reverse().ToArray());
        Value("longcount", a.LongCount());
        Value("longcount-predicate", a.LongCount(x => x > 1));
        Value("longcount-list-where", list.Where(x => x > 1).LongCount());
        Error("longcount-null", () => ((int[])null).LongCount());
        Value("elementat", a.ElementAt(2));
        Value("elementat-list", list.ElementAt(1));
        Value("elementat-where", a.Where(x => x > 1).ElementAt(2));
        Value("elementatordefault", a.ElementAtOrDefault(99));
        Value("elementatordefault-negative", a.ElementAtOrDefault(-1));
        Value("elementatordefault-where", a.Where(x => x > 1).ElementAtOrDefault(1));
        Value("elementat-hashset", hashSet.ElementAt(1));
        Error("elementat-out-of-range", () => a.ElementAt(99));
        Error("elementat-negative", () => a.ElementAt(-1));
        Error("elementat-where-out-of-range", () => a.Where(x => x > 1).ElementAt(99));
        Value("elementat-effects", a.Where(x => { Console.WriteLine("ea-probe:" + x); return x > 1; }).ElementAt(1));
        Value("elementat-negative-effects", a.Where(x => { Console.WriteLine("ean-probe:" + x); return x > 1; }).ElementAtOrDefault(-1));
        Value("tohashset", a.ToHashSet().Count);
        Value("tohashset-where-select", a.Where(x => x > 1).Select(x => x % 2).ToHashSet().Count);
        Line("tohashset-order", a.Select(x => x * 7).ToHashSet());
        Line("tohashset-strings", strings.ToHashSet().Select(x => x ?? "<null>"));
        Error("tohashset-null", () => ((int[])null).ToHashSet());
        Review();
        Families();
        Numeric();
        Dictionaries();
        Batch16();
        Batch17();
        Batch18();
        Batch19();
        Batch20_array(); Batch20_list(); Batch20_enumerable(); Batch20_where(); Batch20_select(); Batch20_skiptake(); Batch20_append(); Batch20_join(); Batch20_leftjoin(); Batch20_rightjoin(); Batch20_groupjoin(); Batch20_join_list(); Batch20_join_enumerable(); Batch20_join_where(); Batch20_join_select(); Batch20_join_traced(); Batch20_join_empty_outer(); Batch20_join_empty_inner(); Batch20_leftjoin_empty_inner(); Batch20_groupjoin_traced(); Batch20_groupby_groups(); Batch20_groupby_element_groups(); Batch20_groupby_result(); Batch20_groupby_result_noelement(); Batch20_groupby_select(); Batch20_groupby_where_select(); Batch20_groupby_list(); Batch20_groupby_empty_result(); Batch20_groupby_traced_groups(); Batch20_distinct(); Batch20_distinct_list(); Batch20_distinct_where(); Batch20_distinctby(); Batch20_intersect(); Batch20_except(); Batch20_union(); Batch20_intersectby(); Batch20_exceptby(); Batch20_orderby(); Batch20_orderby_desc_thenby(); Batch20_order(); Batch20_orderby_where(); Batch20_concat(); Batch20_zip(); Batch20_defaultifempty(); Batch20_chunk_select(); Batch20Comparers();    }
}
