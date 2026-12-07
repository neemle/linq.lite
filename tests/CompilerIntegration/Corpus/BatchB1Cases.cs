#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B batch 1: operator overloads whose last argument is a framework comparer (StringComparer.X, EqualityComparer<T>.Default, Comparer<T>.Default) and the shapes that used to be declined only because of that argument.
// Every row prints the result (or the exception) and the log of the traced lambdas, so Baseline and Soft must agree on values, order, exceptions and evaluation order.
internal static partial class Program
{
    static void BatchB1()
    {
        string[] names = { "b", "B", "a", "A", "c", "b", "C" };
        string[] others = { "B", "d", "a", "D" };
        var lnames = new List<string>(names);
        IEnumerable<string> enames = names;
        int[] a = { 4, 1, 3, 1, 2, 4, 14, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        IEnumerable<int> ea = a;
        var oic = StringComparer.OrdinalIgnoreCase; IEqualityComparer<int> tcB1 = new TraceComparer();
        Outcome("b1-contains-array-oic", () => Show(names.Contains("C", StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-contains-array-ord", () => Show(names.Contains("C", StringComparer.Ordinal)));
        Outcome("b1-contains-array-null", () => Show(names.Contains("C", null)));
        Outcome("b1-contains-array-local", () => Show(names.Contains("C", oic)));
        Outcome("b1-contains-list-oic", () => Show(lnames.Contains("c", StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-contains-enum-oic", () => Show(enames.Contains("zz", StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-contains-where-oic", () => Show(names.Where(n => { T("w", n.Length); return n != "c"; }).Contains("C", StringComparer.OrdinalIgnoreCase))); Value("b1-contains-where-oic-log", TakeLog());
        Outcome("b1-contains-select-oic", () => Show(lnames.Select(n => n + "!").Contains("A!", StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-contains-int-default", () => Show(a.Where(x => T("w", x) > 1).Contains(14, EqualityComparer<int>.Default))); Value("b1-contains-int-default-log", TakeLog());
        Outcome("b1-contains-int-default-miss", () => Show(la.Select(x => T("s", x)).Contains(99, EqualityComparer<int>.Default))); Value("b1-contains-int-default-miss-log", TakeLog());
        Outcome("b1-contains-int-trace", () => Show(a.Where(x => x > 1).Contains(14, tcB1))); Value("b1-contains-int-trace-log", TakeLog());
        Outcome("b1-tohashset-where-oic", () => Show(names.Where(n => n != "c").ToHashSet(StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-tohashset-select-ord", () => Show(lnames.Select(n => n + n).ToHashSet(StringComparer.Ordinal)));
        Outcome("b1-tohashset-where-default", () => Show(a.Where(x => T("w", x) > 1).ToHashSet(EqualityComparer<int>.Default))); Value("b1-tohashset-where-default-log", TakeLog());
        Outcome("b1-tohashset-where-null", () => Show(a.Where(x => x > 1).ToHashSet(null)));
        Outcome("b1-distinct-where-oic", () => Show(names.Where(n => n != "c").Distinct(StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-distinct-where-oic-list", () => Show(names.Where(n => n != "c").Distinct(StringComparer.OrdinalIgnoreCase).ToList()));
        Outcome("b1-distinct-where-oic-count", () => Show(lnames.Where(n => n != "c").Distinct(StringComparer.OrdinalIgnoreCase).Count()));
        Outcome("b1-distinct-select-ordinal", () => Show(names.Select(n => n + "x").Distinct(StringComparer.Ordinal).ToArray()));
        Outcome("b1-distinct-int-default", () => Show(a.Where(x => T("w", x) > 0).Distinct(EqualityComparer<int>.Default).ToArray())); Value("b1-distinct-int-default-log", TakeLog());
        Outcome("b1-distinct-first", () => Show(names.Where(n => n.Length == 1).Distinct(StringComparer.OrdinalIgnoreCase).First()));
        Outcome("b1-distinct-any", () => Show(names.Where(n => n.Length == 2).Distinct(StringComparer.OrdinalIgnoreCase).Any()));
        Outcome("b1-distinctby-oic", () => Show(names.DistinctBy(n => n + "k", StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-distinctby-where-oic", () => Show(lnames.Where(n => n != "c").DistinctBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-intersect-oic", () => Show(names.Intersect(others, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-intersect-where-oic", () => Show(names.Where(n => n != "a").Intersect(others, StringComparer.OrdinalIgnoreCase).ToList()));
        Outcome("b1-intersect-count-oic", () => Show(lnames.Intersect(others, StringComparer.OrdinalIgnoreCase).Count()));
        Outcome("b1-except-oic", () => Show(names.Except(others, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-except-select-oic", () => Show(names.Select(n => n + "").Except(others, StringComparer.OrdinalIgnoreCase).ToList()));
        Outcome("b1-except-int-default", () => Show(a.Except(b, EqualityComparer<int>.Default).ToArray()));
        Outcome("b1-intersectby-oic", () => Show(names.IntersectBy(others, n => n, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-exceptby-oic", () => Show(names.ExceptBy(others, n => n, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-union-oic", () => Show(names.Union(others, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-unionby-oic", () => Show(names.UnionBy(others, n => n, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-groupby-oic", () => Show(names.GroupBy(n => n, StringComparer.OrdinalIgnoreCase).Select(g => g.Key + ":" + string.Join("+", g)).ToArray()));
        Outcome("b1-todictionary-oic", () => Show(names.Distinct().ToDictionary(n => n, StringComparer.OrdinalIgnoreCase).Count));
        Outcome("b1-todictionary-where-oic", () => Show(names.Where(n => n.Length == 1).ToDictionary(n => n.ToLowerInvariant() + n.Length, n => n, StringComparer.OrdinalIgnoreCase).Count));
        Outcome("b1-join-oic", () => Show(names.Join(others, n => n, o => o, (n, o) => n + o, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-join-oic-count", () => Show(names.Join(others, n => n, o => o, (n, o) => n + o, StringComparer.OrdinalIgnoreCase).Count()));
        Outcome("b1-contains-null-source", () => Show(((string[])null!).Contains("a", StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-distinct-null-source", () => Show(((IEnumerable<string>)null!).Where(n => n != "x").Distinct(StringComparer.OrdinalIgnoreCase).ToArray()));
        // ToHashSet(comparer) and Distinct(comparer) straight on a source: the HashSet constructor decides by the runtime type (a HashSet with an equal comparer is copied, an ICollection sizes the table).
        var hsTrace = new HashSet<int>(la, tcB1); FamilyLog.Take();
        var hsOic = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
        IEnumerable<int> ehsTrace = hsTrace;
        IEnumerable<int> lazyInts = a.Select(x => x);
        Outcome("b1-tohashset-direct-array-oic", () => Show(names.ToHashSet(StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-tohashset-direct-list-oic", () => Show(lnames.ToHashSet(StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-tohashset-direct-enum-oic", () => Show(enames.ToHashSet(StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-tohashset-direct-array-trace", () => Show(a.ToHashSet(tcB1))); Value("b1-tohashset-direct-array-trace-log", TakeLog());
        Outcome("b1-tohashset-direct-list-trace", () => Show(la.ToHashSet(tcB1))); Value("b1-tohashset-direct-list-trace-log", TakeLog());
        Outcome("b1-tohashset-direct-hashset-same", () => Show(ehsTrace.ToHashSet(tcB1))); Value("b1-tohashset-direct-hashset-same-log", TakeLog());
        Outcome("b1-tohashset-direct-hashset-other", () => Show(hsOic.ToHashSet(StringComparer.Ordinal)));
        Outcome("b1-tohashset-direct-hashset-null-cmp", () => Show(hsTrace.ToHashSet(null))); Value("b1-tohashset-direct-hashset-null-cmp-log", TakeLog());
        Outcome("b1-tohashset-direct-lazy-trace", () => Show(lazyInts.ToHashSet(tcB1))); Value("b1-tohashset-direct-lazy-trace-log", TakeLog());
        Outcome("b1-tohashset-direct-null-source", () => Show(((string[])null!).ToHashSet(StringComparer.Ordinal)));
        Outcome("b1-distinct-direct-list-oic-array", () => Show(lnames.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-distinct-direct-list-oic-list", () => Show(lnames.Distinct(StringComparer.OrdinalIgnoreCase).ToList()));
        Outcome("b1-distinct-direct-list-oic-count", () => Show(lnames.Distinct(StringComparer.OrdinalIgnoreCase).Count()));
        Outcome("b1-distinct-direct-enum-trace-array", () => Show(ea.Distinct(tcB1).ToArray())); Value("b1-distinct-direct-enum-trace-array-log", TakeLog());
        Outcome("b1-distinct-direct-lazy-trace-list", () => Show(lazyInts.Distinct(tcB1).ToList())); Value("b1-distinct-direct-lazy-trace-list-log", TakeLog());
        Outcome("b1-distinct-direct-hashset-same-count", () => Show(ehsTrace.Distinct(tcB1).Count())); Value("b1-distinct-direct-hashset-same-count-log", TakeLog());
        Outcome("b1-distinct-direct-hashset-other-array", () => Show(((IEnumerable<string>)hsOic).Distinct(StringComparer.Ordinal).ToArray()));
        Outcome("b1-distinct-direct-empty-list", () => Show(new List<string>().Distinct(StringComparer.Ordinal).ToArray()));
        Outcome("b1-distinct-direct-null-cmp", () => Show(((IEnumerable<string>)lnames).Distinct(null).ToArray()));
        Outcome("b1-distinct-direct-null-source", () => Show(((IEnumerable<string>)null!).Distinct(StringComparer.Ordinal).ToArray()));
        // MinBy and MaxBy with a comparer, and with keys that admit null (null keys are skipped; all keys null returns the first element).
        var rev = new ReverseComparerB1<int>(); var revN = new ReverseComparerB1<int?>(); var revStr = new ReverseComparerB1<string?>();
        string?[] sk = { "pear", null, "apple", "fig", "Apple", null };
        string?[] allNull = { null, null };
        int?[] nk = { 5, null, 2, 9, null, 2 };
        var lsk = new List<string?>(sk);
        IEnumerable<string?> esk = sk;
        Outcome("b1-minby-cmp-rev", () => Show(a.MinBy(x => T("k", x % 5), rev))); Value("b1-minby-cmp-rev-log", TakeLog());
        Outcome("b1-maxby-cmp-rev", () => Show(la.MaxBy(x => T("k", x % 5), rev))); Value("b1-maxby-cmp-rev-log", TakeLog());
        Outcome("b1-minby-cmp-null", () => Show(a.MinBy(x => T("k", x % 5), null))); Value("b1-minby-cmp-null-log", TakeLog());
        Outcome("b1-maxby-cmp-default", () => Show(ea.MaxBy(x => T("k", x % 5), Comparer<int>.Default))); Value("b1-maxby-cmp-default-log", TakeLog());
        Outcome("b1-minby-where-cmp-rev", () => Show(a.Where(x => T("w", x) > 1).MinBy(x => T("k", x % 5), rev))); Value("b1-minby-where-cmp-rev-log", TakeLog());
        Outcome("b1-maxby-select-cmp-rev", () => Show(la.Select(x => x * 2).MaxBy(x => T("k", x % 7), rev))); Value("b1-maxby-select-cmp-rev-log", TakeLog());
        Outcome("b1-minby-empty-cmp", () => Show(new int[0].MinBy(x => x, rev)));
        Outcome("b1-minby-empty-ref-cmp", () => Show(new string[0].MinBy(x => x.Length, rev)));
        Outcome("b1-minby-string-key", () => Show(sk.MinBy(s => s)));
        Outcome("b1-maxby-string-key", () => Show(lsk.MaxBy(s => s)));
        Outcome("b1-minby-string-key-oic", () => Show(esk.MinBy(s => s, StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-maxby-string-key-oic", () => Show(sk.MaxBy(s => s, StringComparer.OrdinalIgnoreCase)));
        Outcome("b1-maxby-string-key-rev", () => Show(sk.MaxBy(s => s, revStr)));
        Outcome("b1-minby-allnull", () => Show(allNull.MinBy(s => s)));
        Outcome("b1-maxby-allnull-first", () => Show(new[] { "x", "y" }.MaxBy(s => (string?)null)));
        Outcome("b1-minby-nullable-int", () => Show(nk.MinBy(n => n)));
        Outcome("b1-maxby-nullable-int", () => Show(nk.MaxBy(n => n)));
        Outcome("b1-maxby-nullable-int-key-sel", () => Show(a.MaxBy(x => x % 3 == 0 ? (int?)null : x)));
        Outcome("b1-minby-nullable-int-rev", () => Show(a.MinBy(x => x % 3 == 0 ? (int?)null : x, revN)));
        Outcome("b1-minby-first-null-key", () => Show(new[] { 1, 2, 3 }.MinBy(x => x == 1 ? null : (string?)x.ToString())));
        Outcome("b1-minby-null-key-selector", () => Show(a.MinBy((Func<int, int>)null!, rev)));
        Outcome("b1-minby-null-source", () => Show(((int[])null!).MinBy(x => x, rev)));
        // Indexed TakeWhile, SkipWhile and SelectMany, and SelectMany with a result selector.
        int[][] jag = { new[] { 1, 2 }, new int[0], new[] { 3 }, new[] { 4, 5, 6 } };
        var ljag = new List<int[]>(jag);
        IEnumerable<int[]> ejag = jag;
        Outcome("b1-takewhile-index-array", () => Show(a.TakeWhile((x, i) => T("p", x) + i < 8).ToArray())); Value("b1-takewhile-index-array-log", TakeLog());
        Outcome("b1-takewhile-index-list", () => Show(la.TakeWhile((x, i) => i < 3).ToList()));
        Outcome("b1-takewhile-index-enum-count", () => Show(ea.TakeWhile((x, i) => x + i < 9).Count())); 
        Outcome("b1-takewhile-index-where", () => Show(a.Where(x => T("w", x) > 1).TakeWhile((x, i) => T("p", x) > i).ToArray())); Value("b1-takewhile-index-where-log", TakeLog());
        Outcome("b1-takewhile-index-first", () => Show(a.TakeWhile((x, i) => i < 4).First()));
        Outcome("b1-takewhile-index-sum", () => Show(a.TakeWhile((x, i) => x > i).Sum()));
        Outcome("b1-skipwhile-index-array", () => Show(a.SkipWhile((x, i) => T("p", x) > i).ToArray())); Value("b1-skipwhile-index-array-log", TakeLog());
        Outcome("b1-skipwhile-index-list", () => Show(la.SkipWhile((x, i) => i < 3).ToList()));
        Outcome("b1-skipwhile-index-enum-count", () => Show(ea.SkipWhile((x, i) => x + i < 6).Count()));
        Outcome("b1-skipwhile-index-select", () => Show(a.Select(x => T("s", x) * 2).SkipWhile((x, i) => x > i).ToArray())); Value("b1-skipwhile-index-select-log", TakeLog());
        Outcome("b1-skipwhile-index-all-skipped", () => Show(a.SkipWhile((x, i) => true).ToArray()));
        Outcome("b1-skipwhile-index-none-skipped", () => Show(a.SkipWhile((x, i) => false).Count()));
        Outcome("b1-skipwhile-index-any", () => Show(a.SkipWhile((x, i) => i < 7).Any()));
        Outcome("b1-skipwhile-index-first", () => Show(la.SkipWhile((x, i) => i < 2).First()));
        Outcome("b1-skipwhile-index-null-source", () => Show(((int[])null!).SkipWhile((x, i) => i < 2).ToArray()));
        Outcome("b1-selectmany-index-array", () => Show(jag.SelectMany((r, i) => r.Select(v => v * 10 + i)).ToArray()));
        Outcome("b1-selectmany-index-list-tolist", () => Show(ljag.SelectMany((r, i) => { T("m", i); return r; }).ToList())); Value("b1-selectmany-index-list-tolist-log", TakeLog());
        Outcome("b1-selectmany-index-enum-count", () => Show(ejag.SelectMany((r, i) => r).Count()));
        Outcome("b1-selectmany-index-where", () => Show(jag.SelectMany((r, i) => r).Where(v => T("w", v) > 2).ToArray())); Value("b1-selectmany-index-where-log", TakeLog());
        Outcome("b1-selectmany-index-first", () => Show(jag.SelectMany((r, i) => r).First()));
        Outcome("b1-selectmany-result-array", () => Show(jag.SelectMany(r => r, (r, v) => r.Length * 100 + v).ToArray()));
        Outcome("b1-selectmany-result-list", () => Show(ljag.SelectMany(r => { T("c", r.Length); return r; }, (r, v) => T("r", v)).ToList())); Value("b1-selectmany-result-list-log", TakeLog());
        Outcome("b1-selectmany-result-count", () => Show(ejag.SelectMany(r => r, (r, v) => v).Count()));
        Outcome("b1-selectmany-result-where", () => Show(jag.SelectMany(r => r, (r, v) => v + r.Length).Where(v => v > 3).ToArray()));
        Outcome("b1-selectmany-result-sum", () => Show(jag.SelectMany(r => r, (r, v) => v * 2).Sum()));
        Outcome("b1-selectmany-result-max", () => Show(jag.SelectMany(r => r, (r, v) => v * 2).Max()));
        Outcome("b1-selectmany-result-first", () => Show(jag.SelectMany(r => r, (r, v) => v * 2).First()));
        Outcome("b1-selectmany-index-result-array", () => Show(jag.SelectMany((r, i) => r, (r, v) => v * 10 + r.Length).ToArray()));
        Outcome("b1-selectmany-index-result-list", () => Show(ljag.SelectMany((r, i) => r.Select(v => v + i), (r, v) => T("r", v) + r.Length).ToList())); Value("b1-selectmany-index-result-list-log", TakeLog());
        Outcome("b1-selectmany-result-null-source", () => Show(((int[][])null!).SelectMany(r => r, (r, v) => v).ToArray()));
        // Order, OrderBy and ThenBy with a comparer: the comparer is called as the BCL's sorter calls it, so the logs record the calls.
        Outcome("b1-orderby-cmp-array", () => Show(a.OrderBy(x => T("k", x % 5), rev).ToArray())); Value("b1-orderby-cmp-array-log", TakeLog());
        Outcome("b1-orderby-cmp-list", () => Show(la.OrderBy(x => x % 4, rev).ToList())); Value("b1-orderby-cmp-list-log", TakeLog());
        Outcome("b1-orderby-cmp-enum", () => Show(ea.OrderBy(x => x % 4, rev).ToArray())); Value("b1-orderby-cmp-enum-log", TakeLog());
        Outcome("b1-orderbydesc-cmp-array", () => Show(a.OrderByDescending(x => x % 5, rev).ToArray())); Value("b1-orderbydesc-cmp-array-log", TakeLog());
        Outcome("b1-orderby-cmp-where", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => x % 5, rev).ToArray())); Value("b1-orderby-cmp-where-log", TakeLog());
        Outcome("b1-orderby-cmp-select", () => Show(a.Select(x => x * 3).OrderBy(x => x % 7, rev).Select(x => x + 1).ToList())); Value("b1-orderby-cmp-select-log", TakeLog());
        Outcome("b1-orderby-cmp-null", () => Show(a.OrderBy(x => x % 5, null).ToArray()));
        Outcome("b1-orderby-cmp-default", () => Show(a.OrderBy(x => x % 5, Comparer<int>.Default).ToArray()));
        Outcome("b1-orderby-string-oic", () => Show(names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-orderby-string-ord", () => Show(lnames.OrderBy(n => n, StringComparer.Ordinal).ToArray()));
        Outcome("b1-orderbydesc-string-oic", () => Show(names.OrderByDescending(n => n, StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-orderby-thenby-cmp", () => Show(names.OrderBy(n => n.ToLowerInvariant(), StringComparer.Ordinal).ThenBy(n => n, StringComparer.Ordinal).ToArray()));
        Outcome("b1-orderby-thenby-cmp-rev", () => Show(a.OrderBy(x => x % 3, rev).ThenByDescending(x => x, rev).ToArray())); Value("b1-orderby-thenby-cmp-rev-log", TakeLog());
        Outcome("b1-orderby-thenby-mixed", () => Show(a.OrderBy(x => x % 3).ThenBy(x => x, rev).ToArray())); Value("b1-orderby-thenby-mixed-log", TakeLog());
        Outcome("b1-orderby-thenby-mixed2", () => Show(a.OrderBy(x => x % 3, rev).ThenBy(x => x).ToArray())); Value("b1-orderby-thenby-mixed2-log", TakeLog());
        Outcome("b1-order-cmp-array", () => Show(a.Order(rev).ToArray())); Value("b1-order-cmp-array-log", TakeLog());
        Outcome("b1-orderdesc-cmp-list", () => Show(la.OrderDescending(rev).ToList())); Value("b1-orderdesc-cmp-list-log", TakeLog());
        Outcome("b1-order-cmp-string-oic", () => Show(names.Order(StringComparer.OrdinalIgnoreCase).ToArray()));
        Outcome("b1-order-cmp-null", () => Show(a.Order(null).ToArray()));
        Outcome("b1-orderby-cmp-sum", () => Show(a.OrderBy(x => x % 5, rev).Sum()));
        Outcome("b1-orderby-cmp-all", () => Show(a.OrderBy(x => x % 5, rev).All(x => x > 0))); Value("b1-orderby-cmp-all-log", TakeLog());
        Outcome("b1-orderby-cmp-count", () => Show(a.OrderBy(x => T("k", x), rev).Count())); Value("b1-orderby-cmp-count-log", TakeLog());
        Outcome("b1-orderby-cmp-null-source", () => Show(((int[])null!).OrderBy(x => x, rev).ToArray()));
    }
}

internal sealed class ReverseComparerB1<T> : IComparer<T>
{
    public int Compare(T? x, T? y) { FamilyLog.Log.Add("cmp"); return Comparer<T>.Default.Compare(y, x); }
}
