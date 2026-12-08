#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C3 (stream C): GroupBy behind Where and Select stages. The BCL's GroupBy enumerates the iterator in front of it on the first MoveNext (Lookup.Create), calling the stages of that iterator and the key
// and element selectors one element at a time; the groups are read afterwards. Every row prints the result (or the exception) and the log of every traced lambda; the differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC3()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        var la = new List<int>(a);
        string?[] words = { "b", "B", null, "a", "bb", "a", null };
        Outcome("c3-where-gb-toarray", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Select(g => g.Key + ":" + string.Join("+", g)).ToArray())); Value("c3-where-gb-toarray-log", TakeLog());
        Outcome("c3-where-gb-groups", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).ToArray().Select(g => g.Key + ":" + g.Count()))); Value("c3-where-gb-groups-log", TakeLog());
        Outcome("c3-where-gb-tolist", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Select(g => g.Key).ToList())); Value("c3-where-gb-tolist-log", TakeLog());
        Outcome("c3-where-gb-tolist-capacity", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).ToList().EnsureCapacity(0))); Value("c3-where-gb-tolist-capacity-log", TakeLog());
        Outcome("c3-where-gb-count", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Count())); Value("c3-where-gb-count-log", TakeLog());
        Outcome("c3-where-gb-longcount", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).LongCount())); Value("c3-where-gb-longcount-log", TakeLog());
        Outcome("c3-where-gb-any", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Any())); Value("c3-where-gb-any-log", TakeLog());
        Outcome("c3-where-gb-first", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).First().Key)); Value("c3-where-gb-first-log", TakeLog());
        Outcome("c3-where-gb-single-none", () => Show(a.Where(x => T("w", x) > 100).GroupBy(x => T("k", x % 3)).SingleOrDefault())); Value("c3-where-gb-single-none-log", TakeLog());
        Outcome("c3-where-gb-sum", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Sum(g => g.Key * 10))); Value("c3-where-gb-sum-log", TakeLog());
        Outcome("c3-where-gb-all", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).All(g => T("p", g.Key) < 5))); Value("c3-where-gb-all-log", TakeLog());
        Outcome("c3-where-gb-contains", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3), (k, g) => k).Contains(2))); Value("c3-where-gb-contains-log", TakeLog());
        Outcome("c3-where-gb-element", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3), x => T("e", x * 10)).Select(g => g.Key + ":" + string.Join("+", g)).ToArray())); Value("c3-where-gb-element-log", TakeLog());
        Outcome("c3-where-gb-result", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + g.Count())).ToArray())); Value("c3-where-gb-result-log", TakeLog());
        Outcome("c3-where-gb-result-count", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + g.Count())).Count())); Value("c3-where-gb-result-count-log", TakeLog());
        Outcome("c3-where-gb-element-result", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3), x => T("e", x), (k, g) => T("rs", k * 100 + g.Count())).ToList())); Value("c3-where-gb-element-result-log", TakeLog());
        Outcome("c3-select-gb-toarray", () => Show(a.Select(x => T("s", x * 2)).GroupBy(x => T("k", x % 3)).Select(g => g.Key + ":" + string.Join("+", g)).ToArray())); Value("c3-select-gb-toarray-log", TakeLog());
        Outcome("c3-select-gb-count", () => Show(a.Select(x => T("s", x * 2)).GroupBy(x => T("k", x % 3)).Count())); Value("c3-select-gb-count-log", TakeLog());
        Outcome("c3-where-select-gb-toarray", () => Show(a.Where(x => T("w", x) > 1).Select(x => T("s", x * 2)).GroupBy(x => T("k", x % 3), x => x + 1).Select(g => g.Key + ":" + string.Join("+", g)).ToArray())); Value("c3-where-select-gb-toarray-log", TakeLog());
        Outcome("c3-select-where-gb-toarray", () => Show(a.Select(x => T("s", x * 2)).Where(x => T("w", x) > 4).GroupBy(x => T("k", x % 3)).Select(g => g.Key + ":" + string.Join("+", g)).ToArray())); Value("c3-select-where-gb-toarray-log", TakeLog());
        Outcome("c3-list-where-gb-toarray", () => Show(la.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c3-list-where-gb-toarray-log", TakeLog());
        Outcome("c3-list-select-gb-toarray", () => Show(la.Select(x => T("s", x * 2)).GroupBy(x => T("k", x % 3)).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c3-list-select-gb-toarray-log", TakeLog());
        Outcome("c3-traced-where-gb", () => Show(new TracedSource<int>("src", 3, 1, 2, 1).Where(x => T("w", x) > 1).GroupBy(x => T("k", x)).Select(g => g.Key).ToArray())); Value("c3-traced-where-gb-log", TakeLog());
        Outcome("c3-traced-where-gb-first", () => Show(new TracedSource<int>("src", 3, 1, 2, 1).Where(x => T("w", x) > 1).GroupBy(x => T("k", x)).First().Key)); Value("c3-traced-where-gb-first-log", TakeLog());
        Outcome("c3-traced-empty-where-gb", () => Show(new TracedSource<int>("src").Where(x => T("w", x) > 1).GroupBy(x => T("k", x)).ToArray().Length)); Value("c3-traced-empty-where-gb-log", TakeLog());
        Outcome("c3-empty-where-gb", () => Show(Array.Empty<int>().Where(x => T("w", x) > 1).GroupBy(x => T("k", x)).Count())); Value("c3-empty-where-gb-log", TakeLog());
        Outcome("c3-where-gb-nothing", () => Show(a.Where(x => T("w", x) > 100).GroupBy(x => T("k", x)).ToArray().Length)); Value("c3-where-gb-nothing-log", TakeLog());
        Outcome("c3-where-gb-nullkey", () => Show(words.Where(x => x != "bb").GroupBy(x => x).Select(g => (g.Key ?? "null") + "=" + g.Count()).ToArray()));
        Outcome("c3-where-gb-comparer", () => Show(words.Where(x => x != "bb").GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key ?? "null") + "=" + g.Count()).ToArray()));
        Outcome("c3-where-gb-comparer-traced", () => Show(a.Where(x => x > 1).GroupBy(x => x, new TraceComparer()).Count())); Value("c3-where-gb-comparer-traced-log", TakeLog());
        Outcome("c3-where-gb-key-throws", () => Show(a.Where(x => x > 1).GroupBy(x => x == 3 ? throw new InvalidOperationException("key") : x).ToArray().Length)); Value("c3-where-gb-key-throws-log", TakeLog());
        Outcome("c3-where-throws-gb", () => Show(a.Where(x => x == 3 ? throw new InvalidOperationException("where") : true).GroupBy(x => x).ToArray().Length)); Value("c3-where-throws-gb-log", TakeLog());
        Outcome("c3-where-gb-null-source", () => Show(((int[])null!).Where(x => x > 1).GroupBy(x => x).ToArray().Length));
        Outcome("c3-where-gb-escape", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => x % 3).Select(g => g).ToArray().Select(g => g.Key + ":" + string.Join("+", g)).ToArray()));
        Outcome("c3-where-gb-group-ilist", () => Show(a.Where(x => x > 1).GroupBy(x => x % 3).Select(g => ((IList<int>)g)[0]).ToArray()));
        Outcome("c3-where-gb-last", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Last().Key)); Value("c3-where-gb-last-log", TakeLog());
        Outcome("c3-where-gb-elementat", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).ElementAt(1).Key)); Value("c3-where-gb-elementat-log", TakeLog());
        Outcome("c3-where-gb-todictionary", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).ToDictionary(v => T("dk", v)))); Value("c3-where-gb-todictionary-log", TakeLog());
        Outcome("c3-where-gb-select-last", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Last())); Value("c3-where-gb-select-last-log", TakeLog());
        Outcome("c3-where-gb-select-count", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Count())); Value("c3-where-gb-select-count-log", TakeLog());
        Outcome("c3-where-gb-where-select", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Where(g => T("gw", g.Key) != 1).Select(g => T("sel", g.Key)).ToArray())); Value("c3-where-gb-where-select-log", TakeLog());
        // Take and TakeWhile behind the group and join heads: the iterator in front is enumerated once, no element past the last one taken is pulled, Take(0) does not enumerate at all.
        int[] b = { 1, 4, 7, 2, 4 };
        Outcome("c3-gb-take-toarray", () => Show(a.GroupBy(x => T("k", x % 3)).Take(2).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c3-gb-take-toarray-log", TakeLog());
        Outcome("c3-gb-take-zero", () => Show(a.GroupBy(x => T("k", x % 3)).Take(0).Select(g => g.Key).ToArray())); Value("c3-gb-take-zero-log", TakeLog());
        Outcome("c3-gb-take-negative", () => Show(a.GroupBy(x => T("k", x % 3)).Take(-3).Count())); Value("c3-gb-take-negative-log", TakeLog());
        Outcome("c3-gb-take-more", () => Show(a.GroupBy(x => T("k", x % 3)).Take(50).Select(g => g.Key).ToArray())); Value("c3-gb-take-more-log", TakeLog());
        Outcome("c3-gb-take-count", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).Take(2).Count())); Value("c3-gb-take-count-log", TakeLog());
        Outcome("c3-gb-take-any", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).Take(2).Any())); Value("c3-gb-take-any-log", TakeLog());
        Outcome("c3-gb-take-first", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).Take(2).First())); Value("c3-gb-take-first-log", TakeLog());
        Outcome("c3-gb-take-last", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).Take(2).Last())); Value("c3-gb-take-last-log", TakeLog());
        Outcome("c3-gb-take-sum", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k + 1)).Take(2).Sum())); Value("c3-gb-take-sum-log", TakeLog());
        Outcome("c3-gb-takewhile", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).TakeWhile(v => T("tw", v) != 0).ToArray())); Value("c3-gb-takewhile-log", TakeLog());
        Outcome("c3-gb-takewhile-count", () => Show(a.GroupBy(x => T("k", x % 3)).TakeWhile(g => T("tw", g.Key) != 0).Count())); Value("c3-gb-takewhile-count-log", TakeLog());
        Outcome("c3-gb-take-elementat", () => Show(a.GroupBy(x => T("k", x % 3)).Take(2).ElementAt(1).Key)); Value("c3-gb-take-elementat-log", TakeLog());
        Outcome("c3-gb-take-elementat-out", () => Show(a.GroupBy(x => T("k", x % 3)).Take(2).ElementAtOrDefault(5))); Value("c3-gb-take-elementat-out-log", TakeLog());
        Outcome("c3-gb-where-take", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).Take(1).Select(g => g.Key).ToArray())); Value("c3-gb-where-take-log", TakeLog());
        Outcome("c3-where-gb-take", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).Take(2).Select(g => g.Key).ToArray())); Value("c3-where-gb-take-log", TakeLog());
        Outcome("c3-traced-gb-take", () => Show(new TracedSource<int>("src", 3, 1, 2, 1).GroupBy(x => T("k", x)).Take(1).Select(g => g.Key).ToArray())); Value("c3-traced-gb-take-log", TakeLog());
        Outcome("c3-join-take-toarray", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(3).ToArray())); Value("c3-join-take-toarray-log", TakeLog());
        Outcome("c3-join-take-inside-matches", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(1).ToArray())); Value("c3-join-take-inside-matches-log", TakeLog());
        Outcome("c3-join-take-zero", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(0).ToArray())); Value("c3-join-take-zero-log", TakeLog());
        Outcome("c3-join-take-count", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(2).Count())); Value("c3-join-take-count-log", TakeLog());
        Outcome("c3-join-take-first", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(2).First())); Value("c3-join-take-first-log", TakeLog());
        Outcome("c3-join-takewhile", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).TakeWhile(v => T("tw", v) != 101).ToArray())); Value("c3-join-takewhile-log", TakeLog());
        Outcome("c3-join-select-take", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Take(2).ToArray())); Value("c3-join-select-take-log", TakeLog());
        Outcome("c3-join-where-take", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) != 404).Take(2).ToArray())); Value("c3-join-where-take-log", TakeLog());
        Outcome("c3-join-traced-take", () => Show(new TracedSource<int>("outer", 4, 1, 3).Join(new TracedSource<int>("inner", 1, 4, 4), x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(1).ToArray())); Value("c3-join-traced-take-log", TakeLog());
        Outcome("c3-groupjoin-take", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).Take(3).ToArray())); Value("c3-groupjoin-take-log", TakeLog());
        Outcome("c3-leftjoin-take", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(3).ToArray())); Value("c3-leftjoin-take-log", TakeLog());
        Outcome("c3-rightjoin-take", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(3).ToArray())); Value("c3-rightjoin-take-log", TakeLog());
        // Query syntax: group by, into continuations and join into.
        Outcome("c3-q-group", () => Show((from x in a group x by T("k", x % 3)).Select(g => g.Key + ":" + string.Join("+", g)).ToArray())); Value("c3-q-group-log", TakeLog());
        Outcome("c3-q-group-element", () => Show((from x in a group x * 2 by T("k", x % 3)).Select(g => g.Key + ":" + string.Join("+", g)).ToArray())); Value("c3-q-group-element-log", TakeLog());
        Outcome("c3-q-group-where", () => Show((from x in a where T("w", x) > 1 group x by T("k", x % 3)).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c3-q-group-where-log", TakeLog());
        Outcome("c3-q-group-into", () => Show((from x in a group x by T("k", x % 3) into g select g.Key + ":" + g.Count()).ToArray())); Value("c3-q-group-into-log", TakeLog());
        Outcome("c3-q-group-into-where", () => Show((from x in a group x by T("k", x % 3) into g where T("gw", g.Count()) > 1 select g.Key).ToArray())); Value("c3-q-group-into-where-log", TakeLog());
        Outcome("c3-q-group-into-count", () => Show((from x in a group x by T("k", x % 3) into g select T("s", g.Key)).Count())); Value("c3-q-group-into-count-log", TakeLog());
        Outcome("c3-q-group-into-orderby", () => Show((from x in a group x by x % 3 into g orderby g.Key descending select g.Key + ":" + g.Count()).ToArray()));
        Outcome("c3-q-select-into", () => Show((from x in a select T("s", x * 2) into d where T("w", d) > 4 select d + 1).ToArray())); Value("c3-q-select-into-log", TakeLog());
        Outcome("c3-q-join-into", () => Show((from x in a join y in b on T("ok", x) equals T("ik", y) into ys select x + ":" + ys.Count()).ToArray())); Value("c3-q-join-into-log", TakeLog());
        Outcome("c3-q-join-into-where", () => Show((from x in a join y in b on x equals y into ys where ys.Any() select x + ":" + ys.Count()).ToArray()));
        Outcome("c3-q-join-into-escape", () => Show((from x in a join y in b on x equals y into ys select ys).ToArray().Select(g => string.Join("+", g)).ToArray()));
        Outcome("c3-q-join-into-let", () => Show((from x in a let d = x * 2 join y in b on x equals y into ys select d + ys.Count()).ToArray()));
        Outcome("c3-q-join-into-then-join", () => Show((from x in a join y in b on x equals y into ys join z in b on x equals z select ys.Count() + z).ToArray()));
        Outcome("c3-q-join-plain", () => Show((from x in a join y in b on x equals y select x + y).ToArray()));
        // A join behind Where and Select stages: the outer iterator runs for its first element before the inner sequence is read.
        Outcome("c3-where-join", () => Show(a.Where(x => T("w", x) > 1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c3-where-join-log", TakeLog());
        Outcome("c3-select-join", () => Show(a.Select(x => T("s", x * 2)).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c3-select-join-log", TakeLog());
        Outcome("c3-where-select-join", () => Show(a.Where(x => T("w", x) > 1).Select(x => T("s", x * 2)).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c3-where-select-join-log", TakeLog());
        Outcome("c3-where-join-count", () => Show(a.Where(x => T("w", x) > 1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count())); Value("c3-where-join-count-log", TakeLog());
        Outcome("c3-where-join-first", () => Show(a.Where(x => T("w", x) > 1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First())); Value("c3-where-join-first-log", TakeLog());
        Outcome("c3-where-join-take", () => Show(a.Where(x => T("w", x) > 1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Take(2).ToArray())); Value("c3-where-join-take-log", TakeLog());
        Outcome("c3-where-join-select-last", () => Show(a.Where(x => T("w", x) > 1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Last())); Value("c3-where-join-select-last-log", TakeLog());
        Outcome("c3-where-join-nothing", () => Show(a.Where(x => T("w", x) > 100).Join(new TracedSource<int>("inner", 1, 4), x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c3-where-join-nothing-log", TakeLog());
        Outcome("c3-where-join-empty-inner", () => Show(a.Where(x => T("w", x) > 1).Join(new TracedSource<int>("inner"), x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c3-where-join-empty-inner-log", TakeLog());
        Outcome("c3-traced-where-join", () => Show(new TracedSource<int>("outer", 4, 1, 3).Where(x => T("w", x) > 1).Join(new TracedSource<int>("inner", 1, 4, 4), x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c3-traced-where-join-log", TakeLog());
        Outcome("c3-traced-where-join-first", () => Show(new TracedSource<int>("outer", 4, 1, 3).Where(x => T("w", x) > 1).Join(new TracedSource<int>("inner", 1, 4, 4), x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).First())); Value("c3-traced-where-join-first-log", TakeLog());
        Outcome("c3-list-where-join", () => Show(la.Where(x => T("w", x) > 1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c3-list-where-join-log", TakeLog());
        Outcome("c3-where-join-null-inner", () => Show(a.Where(x => T("w", x) > 1).Join((int[])null!, x => x, y => y, (x, y) => x + y).ToArray()));
        Outcome("c3-where-join-comparer", () => Show(a.Where(x => x > 1).Join(b, x => x, y => y, (x, y) => x + y, new TraceComparer()).ToArray())); Value("c3-where-join-comparer-log", TakeLog());
        Outcome("c3-where-leftjoin", () => Show(a.Where(x => T("w", x) > 1).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c3-where-leftjoin-log", TakeLog());
        Outcome("c3-select-leftjoin-count", () => Show(a.Select(x => T("s", x)).LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Count())); Value("c3-select-leftjoin-count-log", TakeLog());
        Outcome("c3-where-groupjoin", () => Show(a.Where(x => T("w", x) > 1).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).ToArray())); Value("c3-where-groupjoin-log", TakeLog());
        Outcome("c3-where-groupjoin-escape", () => Show(a.Where(x => T("w", x) > 1).GroupJoin(b, x => x, y => y, (x, ys) => ys).ToArray().Select(g => string.Join("+", g)).ToArray()));
        Outcome("c3-select-groupjoin-first", () => Show(a.Select(x => T("s", x)).GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).First())); Value("c3-select-groupjoin-first-log", TakeLog());
        Outcome("c3-where-rightjoin", () => Show(a.Where(x => T("w", x) > 1).RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).ToArray())); Value("c3-where-rightjoin-log", TakeLog());
        Outcome("c3-q-where-join", () => Show((from x in a where x > 1 join y in b on x equals y select x + y).ToArray()));
        Outcome("c3-q-let-join-into", () => Show((from x in a let d = x * 2 join y in b on x equals y into ys select d + ys.Count()).ToArray()));
    }
}
