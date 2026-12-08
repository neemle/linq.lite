#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 23 (benchmark-driven changes of the emitters): one key of an integral type is sorted as one 64-bit value per element ((key << 32) | index), a count over an array or a list through stages that
// cannot grow the sequence is not overflow-checked, Union and Concat read their two array operands by index, a Join builds its lookup from an array inner by index, and GroupBy(key).Count() with a
// primitive key counts distinct keys in a set. Every row prints the result and the trace of every traced selector, so Baseline and Soft must agree on values, order, ties and exceptions.
namespace Corpus23
{
    // A user type named List<T>: the count over it may not be unchecked (only the framework List<T> is bounded by an int length), whatever its name.
    internal sealed class List<T> : IEnumerable<T>
    {
        private readonly T[] items;
        internal List(params T[] items) { this.items = items; }
        public IEnumerator<T> GetEnumerator() { foreach (var item in items) yield return item; }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

internal static partial class Program
{
    [CorpusEntry] static void Batch23()
    {
        int[] n = { 5, -3, int.MinValue, 0, int.MaxValue, -3, 7, int.MinValue, 1 };
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var ln = new List<int>(n);
        IEnumerable<int> eb = b;
        int[] extra = { 5, 99, 99, 0 };
        int[] none = new int[0];
        int[] nothing = null!;
        int[] removed = { 5, 7 };
        int[] common = { 5, 7, -3 };
        string?[] more = { "b", "c", null };
        string?[] s = { "b", null, "a", "b", null };
        Item[] items = { new Item("p", 3, 200), new Item("q", 1, 5), new Item("r", 3, 7), new Item("s", 0, 200), new Item("t", 1, 5), new Item("u", 250, 250) };
        // Sorting by one integral key: sign, extremes, ties (stable), descending, every width.
        Outcome("b23-orderby-neg", () => Show(n.OrderBy(x => x).ToArray()));
        Outcome("b23-orderbydesc-neg", () => Show(n.OrderByDescending(x => x).ToArray()));
        Outcome("b23-order-neg", () => Show(n.Order().ToArray()));
        Outcome("b23-orderdesc-neg", () => Show(n.OrderDescending().ToArray()));
        Outcome("b23-orderby-key-traced", () => Show(n.OrderBy(x => T("k", x)).ToArray())); Value("b23-orderby-key-traced-log", TakeLog());
        Outcome("b23-orderby-ties", () => Show(items.OrderBy(x => x.Group).Select(x => x.Name).ToArray()));
        Outcome("b23-orderbydesc-ties", () => Show(items.OrderByDescending(x => x.Value).Select(x => x.Name).ToArray()));
        Outcome("b23-orderby-short", () => Show(items.OrderBy(x => (short)(x.Value - 100)).Select(x => x.Name).ToArray()));
        Outcome("b23-orderbydesc-short", () => Show(items.OrderByDescending(x => (short)(x.Value - 100)).Select(x => x.Name).ToArray()));
        Outcome("b23-orderby-sbyte", () => Show(items.OrderBy(x => (sbyte)(x.Value - 100)).Select(x => x.Name).ToArray()));
        Outcome("b23-orderby-byte", () => Show(items.OrderBy(x => (byte)x.Value).Select(x => x.Name).ToArray()));
        Outcome("b23-orderbydesc-byte", () => Show(items.OrderByDescending(x => (byte)x.Value).Select(x => x.Name).ToArray()));
        Outcome("b23-orderby-ushort", () => Show(items.OrderBy(x => (ushort)(x.Value * 200)).Select(x => x.Name).ToArray()));
        Outcome("b23-orderby-char", () => Show(items.OrderBy(x => (char)('a' + x.Group)).Select(x => x.Name).ToArray()));
        Outcome("b23-orderby-uint", () => Show(items.OrderBy(x => 4000000000u + (uint)x.Value).Select(x => x.Name).ToArray()));
        Outcome("b23-orderbydesc-uint", () => Show(items.OrderByDescending(x => 4294967295u - (uint)x.Value).Select(x => x.Name).ToArray()));
        Outcome("b23-orderby-select", () => Show(n.OrderBy(x => x).Select(x => x / 2).ToArray()));
        Outcome("b23-orderby-list", () => Show(ln.OrderByDescending(x => x).ToList()));
        Outcome("b23-orderby-where", () => Show(n.Where(x => x != 0).OrderBy(x => x).ToArray()));
        Outcome("b23-orderby-empty", () => Show(none.OrderBy(x => x).ToArray()));
        Outcome("b23-orderby-throws", () => Show(n.OrderBy(x => 10 / (x + 3)).ToArray())); Value("b23-orderby-throws-log", TakeLog());
        Outcome("b23-orderby-traced-throws", () => Show(n.OrderBy(x => T("k", 10 / (x + 3))).ToArray())); Value("b23-orderby-traced-throws-log", TakeLog());
        // Counting: no overflow check over an array or a list, with and without a predicate.
        Outcome("b23-count-pred", () => Show(n.Count(x => x > 0)));
        Outcome("b23-count-pred-traced", () => Show(n.Count(x => T("p", x) > 0))); Value("b23-count-pred-traced-log", TakeLog());
        Outcome("b23-count-list", () => Show(ln.Count(x => x < 0)));
        Outcome("b23-count-where", () => Show(n.Where(x => x != 0).Count(x => x > 0)));
        Outcome("b23-count-skip-take", () => Show(n.Skip(2).Take(4).Count(x => x != 0)));
        Outcome("b23-longcount-pred", () => Show(n.LongCount(x => x < 0)));
        Outcome("b23-count-except", () => Show(n.Except(removed).Count()));
        Outcome("b23-count-intersect", () => Show(n.Intersect(common).Count()));
        Outcome("b23-count-distinct-pred", () => Show(n.Distinct().Count(x => x > 0)));
        // Union by index.
        Outcome("b23-union-dups", () => Show(n.Union(extra).ToArray()));
        Outcome("b23-union-empty-first", () => Show(none.Union(n).ToArray()));
        Outcome("b23-union-empty-second", () => Show(n.Union(none).ToArray()));
        Outcome("b23-union-both-empty", () => Show(none.Union(none).ToArray()));
        Outcome("b23-union-null-second", () => Show(n.Union(nothing).ToArray()));
        Outcome("b23-union-strings", () => Show(s.Union(more).ToArray()));
        Outcome("b23-union-list", () => Show(ln.ToArray().Union(a).ToList()));
        Outcome("b23-concat-arrays", () => Show(a.Concat(b).ToArray()));
        Outcome("b23-concat-sum", () => Show(a.Concat(b).Sum()));
        Outcome("b23-concat-null-second", () => Show(a.Concat(nothing).ToArray()));
        // Join: the inner sequence as an array, a list, an interface-typed array and a traced sequence.
        Outcome("b23-join-array", () => Show(a.Join(b, x => T("o", x % 3), y => T("i", y % 3), (x, y) => x * 10 + y).ToArray())); Value("b23-join-array-log", TakeLog());
        Outcome("b23-join-list", () => Show(a.Join(new List<int>(b), x => x % 3, y => y % 3, (x, y) => x * 10 + y).ToArray()));
        Outcome("b23-join-interface", () => Show(a.Join(eb, x => x % 3, y => y % 3, (x, y) => x * 10 + y).ToArray()));
        Outcome("b23-join-traced", () => Show(a.Join(new TracedSource<int>("in", 1, 4, 7), x => x % 3, y => y % 3, (x, y) => x * 10 + y).ToArray())); Value("b23-join-traced-log", TakeLog());
        Outcome("b23-join-inner-throws", () => Show(a.Join(b, x => x, y => 10 / (y - 4), (x, y) => x).ToArray()));
        Outcome("b23-join-strings-null", () => Show(s.Join(new string?[] { "a", null, "b" }, x => x, y => y, (x, y) => x + "/" + y).ToArray()));
        Outcome("b23-join-count", () => Show(a.Join(b, x => x % 3, y => y % 3, (x, y) => x + y).Count()));
        Outcome("b23-rightjoin-array", () => Show(a.RightJoin(b, x => x % 3, y => y % 3, (x, y) => x * 10 + y).ToArray()));
        Outcome("b23-leftjoin-array", () => Show(a.LeftJoin(b, x => x % 5, y => y % 5, (x, y) => x * 10 + y).ToArray()));
        // Arrays of rectangular arrays (the element type int[,] prints its rank specifier before the outer one) and a user type named List<T>.
        int[][,] grids = { new int[1, 2], new int[2, 1] };
        int[][,] moreGrids = { grids[0], new int[3, 1] };
        var userList = new Corpus23.List<int>(1, 2, 3, 4);
        Outcome("b23-concat-grids", () => Show(grids.Concat(moreGrids).ToArray().Length));
        Outcome("b23-union-grids", () => Show(grids.Union(moreGrids).ToArray().Length));
        Outcome("b23-join-grids", () => Show(grids.Join(moreGrids, g => g.Length, h => h.Length, (g, h) => g.Length + h.Length).ToArray()));
        Outcome("b23-count-user-list", () => Show(userList.Count(x => x > 1)));
        // GroupBy(key).Count() over primitive keys.
        Outcome("b23-groupby-count-int", () => Show(n.GroupBy(x => x % 3).Count()));
        Outcome("b23-groupby-count-long", () => Show(n.GroupBy(x => (long)x * 3).Count()));
        Outcome("b23-groupby-count-bool", () => Show(n.GroupBy(x => x > 0).Count()));
        Outcome("b23-groupby-count-char", () => Show(items.GroupBy(x => (char)('a' + x.Group)).Count()));
        Outcome("b23-groupby-count-string", () => Show(s.GroupBy(x => x).Count()));
        Outcome("b23-groupby-count-empty", () => Show(none.GroupBy(x => x).Count()));
        Outcome("b23-groupby-count-list", () => Show(ln.GroupBy(x => x % 4).Count()));
        Outcome("b23-groupby-count-traced", () => Show(n.GroupBy(x => T("k", x % 2)).Count())); Value("b23-groupby-count-traced-log", TakeLog());
        Outcome("b23-groupby-count-throws", () => Show(n.GroupBy(x => T("k", 10 / (x + 3))).Count())); Value("b23-groupby-count-throws-log", TakeLog());
    }
}
