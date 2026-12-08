#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C1 (stream C: grouping, joins and escaping results). Every row prints what System.Linq computes plus the log of every traced lambda and source; the differential (Baseline against Soft)
// is the only claim. The rows cover what the BCL's own Grouping and Lookup do that a plain loop would not: the group object is an IList<T> (Count, indexer, Contains, CopyTo, the not-supported
// mutators) whatever user code does with it, ToLookup returns the lookup (Count, indexer, Contains, enumeration order, null keys, a comparer, the shared empty lookup), Count of a GroupBy with a result
// selector is answered from the lookup without calling the selector while LongCount and Any enumerate the groups, and Last, ElementAt and ToDictionary read the group iterator by enumerating it.
internal static partial class Program
{
    [CorpusEntry] static void BatchC1()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        string?[] words = { "b", "B", null, "a", "bb", "a", null };
        // Count, LongCount and Any of a GroupBy with a result selector (Grouping.SpeedOpt GetCount builds the lookup and never calls the selector; Any takes the first group through the selector; LongCount enumerates).
        Outcome("c1-gb-result-count", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + g.Count())).Count())); Value("c1-gb-result-count-log", TakeLog());
        Outcome("c1-gb-result-longcount", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + g.Count())).LongCount())); Value("c1-gb-result-longcount-log", TakeLog());
        Outcome("c1-gb-result-any", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + g.Count())).Any())); Value("c1-gb-result-any-log", TakeLog());
        Outcome("c1-gb-result-element-count", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + g.Count())).Count())); Value("c1-gb-result-element-count-log", TakeLog());
        Outcome("c1-gb-result-element-any", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x * 10), (k, g) => T("rs", k * 100 + g.Count())).Any())); Value("c1-gb-result-element-any-log", TakeLog());
        Outcome("c1-gb-result-list-count", () => Show(la.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).Count())); Value("c1-gb-result-list-count-log", TakeLog());
        Outcome("c1-gb-result-traced-count", () => Show(new TracedSource<int>("src", 1, 2, 3, 2).GroupBy(x => T("k", x), (k, g) => T("rs", k)).Count())); Value("c1-gb-result-traced-count-log", TakeLog());
        Outcome("c1-gb-result-traced-any", () => Show(new TracedSource<int>("src", 1, 2, 3, 2).GroupBy(x => T("k", x), (k, g) => T("rs", k)).Any())); Value("c1-gb-result-traced-any-log", TakeLog());
        Outcome("c1-gb-result-empty-count", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x), (k, g) => T("rs", k)).Count())); Value("c1-gb-result-empty-count-log", TakeLog());
        Outcome("c1-gb-result-emptyarray-count", () => Show(Array.Empty<int>().GroupBy(x => T("k", x), (k, g) => T("rs", k)).Count())); Value("c1-gb-result-emptyarray-count-log", TakeLog());
        Outcome("c1-gb-result-throw-count", () => Show(a.GroupBy(x => x == 2 ? throw new InvalidOperationException("key") : x, (k, g) => T("rs", k)).Count())); Value("c1-gb-result-throw-count-log", TakeLog());
        Outcome("c1-gb-result-comparer-count", () => Show(a.GroupBy(x => x, (k, g) => k, new TraceComparer()).Count())); Value("c1-gb-result-comparer-count-log", TakeLog());
        // Last, ElementAt and ToDictionary after a GroupBy read the group iterator by enumerating it (the first MoveNext builds the lookup).
        Outcome("c1-gb-last", () => Show(a.GroupBy(x => T("k", x % 3)).Last().Key)); Value("c1-gb-last-log", TakeLog());
        Outcome("c1-gb-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3)).LastOrDefault()!.Key)); Value("c1-gb-lastordefault-log", TakeLog());
        Outcome("c1-gb-last-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Last(g => T("p", g.Key) < 2).Key)); Value("c1-gb-last-pred-log", TakeLog());
        Outcome("c1-gb-lastordefault-pred", () => Show(a.GroupBy(x => T("k", x % 3)).LastOrDefault(g => T("p", g.Key) > 5))); Value("c1-gb-lastordefault-pred-log", TakeLog());
        Outcome("c1-gb-last-empty", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x)).Last())); Value("c1-gb-last-empty-log", TakeLog());
        Outcome("c1-gb-result-last", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + g.Count())).Last())); Value("c1-gb-result-last-log", TakeLog());
        Outcome("c1-gb-result-last-pred", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x), (k, g) => T("rs", k * 100 + g.Count())).Last(v => T("p", v) > 100))); Value("c1-gb-result-last-pred-log", TakeLog());
        Outcome("c1-gb-result-lastordefault", () => Show(new TracedSource<int>("src", 3, 1, 2).GroupBy(x => T("k", x), (k, g) => T("rs", k)).LastOrDefault())); Value("c1-gb-result-lastordefault-log", TakeLog());
        Outcome("c1-gb-elementat", () => Show(a.GroupBy(x => T("k", x % 3)).ElementAt(2).Key)); Value("c1-gb-elementat-log", TakeLog());
        Outcome("c1-gb-elementat-first", () => Show(a.GroupBy(x => T("k", x % 3)).ElementAt(0).Key)); Value("c1-gb-elementat-first-log", TakeLog());
        Outcome("c1-gb-elementat-out", () => Show(a.GroupBy(x => T("k", x % 3)).ElementAt(20).Key)); Value("c1-gb-elementat-out-log", TakeLog());
        Outcome("c1-gb-elementat-negative", () => Show(a.GroupBy(x => T("k", x % 3)).ElementAt(-1).Key)); Value("c1-gb-elementat-negative-log", TakeLog());
        Outcome("c1-gb-elementatordefault", () => Show(a.GroupBy(x => T("k", x % 3)).ElementAtOrDefault(1)!.Key)); Value("c1-gb-elementatordefault-log", TakeLog());
        Outcome("c1-gb-elementatordefault-out", () => Show(a.GroupBy(x => T("k", x % 3)).ElementAtOrDefault(20))); Value("c1-gb-elementatordefault-out-log", TakeLog());
        Outcome("c1-gb-result-elementat", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 100 + g.Count())).ElementAt(1))); Value("c1-gb-result-elementat-log", TakeLog());
        Outcome("c1-gb-result-elementat-negative", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).ElementAt(-1))); Value("c1-gb-result-elementat-negative-log", TakeLog());
        Outcome("c1-gb-result-elementatordefault", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).ElementAtOrDefault(20))); Value("c1-gb-result-elementatordefault-log", TakeLog());
        Outcome("c1-gb-todictionary", () => Show(a.GroupBy(x => T("k", x % 3)).ToDictionary(g => T("dk", g.Key), g => g.Count()))); Value("c1-gb-todictionary-log", TakeLog());
        Outcome("c1-gb-todictionary-groups", () => Show(a.GroupBy(x => T("k", x % 3), x => x * 2).ToDictionary(g => g.Key).Select(p => p.Key + "=" + Show(p.Value)))); Value("c1-gb-todictionary-groups-log", TakeLog());
        Outcome("c1-gb-result-todictionary", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).ToDictionary(v => T("dk", v)))); Value("c1-gb-result-todictionary-log", TakeLog());
        Outcome("c1-gb-where-last", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).Last().Key)); Value("c1-gb-where-last-log", TakeLog());
        Outcome("c1-gb-where-elementat", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).ElementAt(1).Key)); Value("c1-gb-where-elementat-log", TakeLog());
        Outcome("c1-gb-where-todictionary", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).ToDictionary(g => g.Key, g => g.Count()))); Value("c1-gb-where-todictionary-log", TakeLog());
        Outcome("c1-gb-traced-last", () => Show(new TracedSource<int>("src", 1, 2, 3, 2).GroupBy(x => T("k", x)).Last().Key)); Value("c1-gb-traced-last-log", TakeLog());
        Outcome("c1-gb-list-last", () => Show(la.GroupBy(x => T("k", x % 3), x => T("e", x)).Last().Key)); Value("c1-gb-list-last-log", TakeLog());
        // The groups are the BCL's grouping: an IList<T> (and ICollection<T>), with its members, whatever user code does with them.
        Outcome("c1-gb-group-type", () => Show(a.GroupBy(x => x % 3).Select(g => g is IList<int>).ToArray()));
        Outcome("c1-gb-group-collection", () => Show(a.GroupBy(x => x % 3).Select(g => g is ICollection<int> c ? c.Count : -1).ToArray()));
        Outcome("c1-gb-group-ilist-index", () => Show(a.GroupBy(x => x % 3).Select(g => ((IList<int>)g)[0]).ToArray()));
        Outcome("c1-gb-group-ilist-index-out", () => Show(a.GroupBy(x => x % 3).Select(g => ((IList<int>)g)[10]).ToArray()));
        Outcome("c1-gb-group-ilist-indexof", () => Show(a.GroupBy(x => x % 3).Select(g => ((IList<int>)g).IndexOf(4)).ToArray()));
        Outcome("c1-gb-group-ilist-contains", () => Show(a.GroupBy(x => x % 3).Select(g => ((IList<int>)g).Contains(3)).ToArray()));
        Outcome("c1-gb-group-copyto", () => Show(a.GroupBy(x => x % 3).Select(g => { var d = new int[10]; ((IList<int>)g).CopyTo(d, 2); return string.Join(".", d); }).ToArray()));
        Outcome("c1-gb-group-readonly", () => Show(a.GroupBy(x => x % 3).Select(g => ((ICollection<int>)g).IsReadOnly).ToArray()));
        Outcome("c1-gb-group-add", () => Show(a.GroupBy(x => x % 3).Select(g => { ((ICollection<int>)g).Add(1); return 0; }).ToArray()));
        Outcome("c1-gb-group-clear", () => Show(a.GroupBy(x => x % 3).Select(g => { ((ICollection<int>)g).Clear(); return 0; }).ToArray()));
        Outcome("c1-gb-group-remove", () => Show(a.GroupBy(x => x % 3).Select(g => ((ICollection<int>)g).Remove(1)).ToArray()));
        Outcome("c1-gb-group-insert", () => Show(a.GroupBy(x => x % 3).Select(g => { ((IList<int>)g).Insert(0, 1); return 0; }).ToArray()));
        Outcome("c1-gb-group-removeat", () => Show(a.GroupBy(x => x % 3).Select(g => { ((IList<int>)g).RemoveAt(0); return 0; }).ToArray()));
        Outcome("c1-gb-group-set-index", () => Show(a.GroupBy(x => x % 3).Select(g => { ((IList<int>)g)[0] = 1; return 0; }).ToArray()));
        Outcome("c1-gb-group-count", () => Show(a.GroupBy(x => x % 3).Select(g => g.Key + "=" + g.Count()).ToArray()));
        Outcome("c1-gb-group-first-last", () => Show(a.GroupBy(x => x % 3).Select(g => g.First() + ":" + g.Last() + ":" + g.ElementAt(1 % g.Count())).ToArray()));
        Outcome("c1-gb-group-toarray", () => Show(a.GroupBy(x => x % 3).Select(g => g.ToArray()).ToArray()));
        Outcome("c1-gb-group-tolist", () => Show(a.GroupBy(x => x % 3).Select(g => g.ToList()).ToArray()));
        Outcome("c1-gb-group-enumerator-twice", () => Show(a.GroupBy(x => x % 3).Select(g => string.Join("+", g) + "/" + string.Join("+", g)).ToArray()));
        Outcome("c1-gb-group-manual-enumerator", () => Show(a.GroupBy(x => x % 3).Select(g => { using var e = g.GetEnumerator(); var n = 0; while (e.MoveNext()) n += e.Current; return n; }).ToArray()));
        Outcome("c1-gb-group-escape", () => Show(a.GroupBy(x => x % 3).Select(g => g).ToArray().Select(g => g.Key + ":" + string.Join("+", g)).ToArray()));
        Outcome("c1-gb-group-escape-where", () => Show(a.GroupBy(x => x % 3).Where(g => g.Count() > 1).Select(g => g.Key).ToArray()));
        Outcome("c1-gb-group-array-type", () => Show(a.GroupBy(x => x % 3).ToArray().Select(g => g is IList<int>).ToArray()));
        Outcome("c1-gb-group-list-type", () => Show(a.GroupBy(x => x % 3).ToList().Select(g => g is IList<int>).ToArray()));
        Outcome("c1-gb-group-first", () => Show(a.GroupBy(x => x % 3).First() is IList<int> l ? l.Count : -1));
        Outcome("c1-gb-group-last-list", () => Show(((IList<int>)la.GroupBy(x => x % 3).Last())[0]));
        Outcome("c1-gb-group-orderby", () => Show(a.GroupBy(x => x % 3).Select(g => g).OrderByDescending(g => g.Key).Select(g => g.Key).ToArray()));
        Outcome("c1-gb-group-sum", () => Show(a.GroupBy(x => x % 3).Sum(g => g.Count())));
        Outcome("c1-gb-group-contains", () => { var g = a.GroupBy(x => x % 3).First(); return a.GroupBy(x => x % 3).Contains(g); });
        Outcome("c1-gb-group-nullkey", () => Show(words.GroupBy(x => x).Select(g => (g.Key ?? "null") + "=" + g.Count()).ToArray()));
        Outcome("c1-gb-group-nullkey-last", () => Show(words.GroupBy(x => x).Last().Key ?? "null"));
        Outcome("c1-gb-group-comparer", () => Show(words.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key ?? "null") + "=" + g.Count()).ToArray()));
        // GroupJoin: the group handed to the result selector is the lookup's own group (or an empty array), and it can be kept, returned or inspected.
        Outcome("c1-gj-escape", () => Show(a.GroupJoin(b, x => x, y => y, (x, ys) => ys).ToArray().Select(g => string.Join("+", g)).ToArray()));
        Outcome("c1-gj-type", () => Show(a.GroupJoin(b, x => x, y => y, (x, ys) => ys is IList<int>).ToArray()));
        Outcome("c1-gj-count", () => Show(a.GroupJoin(b, x => x, y => y, (x, ys) => x + ":" + ys.Count()).ToArray()));
        Outcome("c1-gj-index", () => Show(a.GroupJoin(b, x => x, y => y, (x, ys) => ys.Count() == 0 ? -1 : ((IList<int>)ys)[0]).ToArray()));
        Outcome("c1-gj-toarray-in-selector", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => ys.ToArray().Length).ToArray())); Value("c1-gj-toarray-in-selector-log", TakeLog());
        Outcome("c1-gj-first", () => Show(a.GroupJoin(b, x => x, y => y, (x, ys) => ys.FirstOrDefault()).ToArray()));
        Outcome("c1-gj-last", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => ys).Last().Count())); Value("c1-gj-last-log", TakeLog());
        Outcome("c1-gj-traced-escape", () => Show(new TracedSource<int>("outer", 4, 1, 3).GroupJoin(new TracedSource<int>("inner", 1, 4, 4), x => T("ok", x), y => T("ik", y), (x, ys) => ys).ToArray().Select(g => g.Count()).ToArray())); Value("c1-gj-traced-escape-log", TakeLog());
        // ToLookup returns the BCL lookup: ILookup members, the group objects, the order of the groups, null keys, a comparer, the shared empty lookup.
        Outcome("c1-tl-count", () => Show(a.ToLookup(x => x % 3).Count));
        Outcome("c1-tl-count-traced", () => Show(new TracedSource<int>("src", 1, 2, 3, 2).ToLookup(x => T("k", x)).Count)); Value("c1-tl-count-traced-log", TakeLog());
        Outcome("c1-tl-indexer", () => Show(a.ToLookup(x => T("k", x % 3))[1])); Value("c1-tl-indexer-log", TakeLog());
        Outcome("c1-tl-indexer-missing", () => Show(a.ToLookup(x => x % 3)[99]));
        Outcome("c1-tl-indexer-missing-count", () => Show(a.ToLookup(x => x % 3)[99].Count()));
        Outcome("c1-tl-contains", () => Show(a.ToLookup(x => x % 3).Contains(2) + "," + a.ToLookup(x => x % 3).Contains(7)));
        Outcome("c1-tl-enumerate", () => Show(a.ToLookup(x => x % 3).Select(g => g.Key + ":" + string.Join("+", g)).ToArray()));
        Outcome("c1-tl-enumerate-element", () => Show(a.ToLookup(x => x % 3, x => T("e", x * 2)).Select(g => g.Key + ":" + string.Join("+", g)).ToArray())); Value("c1-tl-enumerate-element-log", TakeLog());
        Outcome("c1-tl-order", () => Show(a.ToLookup(x => x % 3).Select(g => g.Key).ToArray()));
        Outcome("c1-tl-null-key", () => Show(words.ToLookup(x => x).Count));
        Outcome("c1-tl-null-key-group", () => Show(words.ToLookup(x => x)[null].Count()));
        Outcome("c1-tl-null-key-contains", () => Show(words.ToLookup(x => x).Contains(null)));
        Outcome("c1-tl-comparer", () => Show(words.ToLookup(x => x, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key ?? "null") + "=" + g.Count()).ToArray()));
        Outcome("c1-tl-comparer-traced", () => Show(a.ToLookup(x => x, new TraceComparer()).Count)); Value("c1-tl-comparer-traced-log", TakeLog());
        Outcome("c1-tl-comparer-element", () => Show(words.ToLookup(x => x, x => x?.Length ?? -1, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key ?? "null") + "=" + string.Join("+", g)).ToArray()));
        Outcome("c1-tl-list", () => Show(la.ToLookup(x => x % 2).Select(g => g.Key + ":" + g.Count()).ToArray()));
        Outcome("c1-tl-where", () => Show(a.Where(x => T("w", x) > 1).ToLookup(x => T("k", x % 3)).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c1-tl-where-log", TakeLog());
        Outcome("c1-tl-select", () => Show(a.Select(x => T("s", x)).ToLookup(x => x % 3).Count)); Value("c1-tl-select-log", TakeLog());
        Outcome("c1-tl-select-element", () => Show(a.Where(x => x > 1).ToLookup(x => x % 3, x => x * 2).Select(g => g.Key + ":" + string.Join("+", g)).ToArray()));
        Outcome("c1-tl-empty-array", () => Show(Array.Empty<int>().ToLookup(x => x).Count));
        Outcome("c1-tl-empty-array-same", () => Show(ReferenceEquals(Array.Empty<int>().ToLookup(x => x), new int[0].ToLookup(x => x))));
        Outcome("c1-tl-empty-array-element-same", () => Show(ReferenceEquals(Array.Empty<int>().ToLookup(x => x, x => x * 2), new int[0].ToLookup(x => x, x => x * 2))));
        Outcome("c1-tl-empty-where-same", () => Show(ReferenceEquals(Array.Empty<int>().Where(x => x > 0).ToLookup(x => x), new int[0].Where(x => x < 0).ToLookup(x => x))));
        Outcome("c1-tl-empty-list", () => Show(new List<int>().ToLookup(x => x).Count));
        Outcome("c1-tl-empty-list-same", () => Show(ReferenceEquals(new List<int>().ToLookup(x => x), new List<int>().ToLookup(x => x))));
        Outcome("c1-tl-empty-contains", () => Show(Array.Empty<int>().ToLookup(x => x).Contains(1)));
        Outcome("c1-tl-empty-indexer", () => Show(Array.Empty<int>().ToLookup(x => x)[1].Count()));
        Outcome("c1-tl-empty-enumerate", () => Show(Array.Empty<int>().ToLookup(x => x).Select(g => g.Key).ToArray()));
        Outcome("c1-tl-null-source", () => Show(((int[])null!).ToLookup(x => x).Count));
        Outcome("c1-tl-collection", () => Show(a.ToLookup(x => x % 3) is ICollection<IGrouping<int, int>> c ? c.Count : -1));
        Outcome("c1-tl-readonly-collection", () => Show(a.ToLookup(x => x % 3) is IReadOnlyCollection<IGrouping<int, int>> c ? c.Count : -1));
        Outcome("c1-tl-collection-contains", () => { var l = a.ToLookup(x => x % 3); return ((ICollection<IGrouping<int, int>>)l).Contains(l.First()) + "," + ((ICollection<IGrouping<int, int>>)l).Contains(a.ToLookup(x => x % 3).First()); });
        Outcome("c1-tl-collection-copyto", () => { var l = a.ToLookup(x => x % 3); var d = new IGrouping<int, int>[5]; ((ICollection<IGrouping<int, int>>)l).CopyTo(d, 1); return string.Join(",", d.Select(g => g == null ? "-" : g.Key.ToString())); });
        Outcome("c1-tl-collection-copyto-short", () => { var l = a.ToLookup(x => x % 3); var d = new IGrouping<int, int>[2]; ((ICollection<IGrouping<int, int>>)l).CopyTo(d, 1); return 0; });
        Outcome("c1-tl-collection-add", () => { ((ICollection<IGrouping<int, int>>)a.ToLookup(x => x % 3)).Add(null!); return 0; });
        Outcome("c1-tl-collection-readonly", () => ((ICollection<IGrouping<int, int>>)a.ToLookup(x => x % 3)).IsReadOnly);
        Outcome("c1-tl-group-ilist", () => Show(a.ToLookup(x => x % 3).Select(g => g is IList<int> l ? l[0] : -1).ToArray()));
        Outcome("c1-tl-group-same", () => { var l = a.ToLookup(x => x % 3); return ReferenceEquals(l.First(), l.First()) + "," + ReferenceEquals(l.First(), l.First(g => g.Key == l.First().Key)); });
        Outcome("c1-tl-group-reread", () => { var l = a.ToLookup(x => x % 3); return string.Join("/", l.Select(g => string.Join("+", g))) + ";" + string.Join("/", l.Select(g => string.Join("+", g))); });
        Outcome("c1-tl-select-after", () => Show(a.ToLookup(x => x % 3).Select(g => g.Key * 10 + g.Count()).ToArray()));
        Outcome("c1-tl-toarray-after", () => Show(a.ToLookup(x => x % 3).ToArray().Length));
        Outcome("c1-tl-orderby-after", () => Show(a.ToLookup(x => x % 3).OrderByDescending(g => g.Key).Select(g => g.Key).ToArray()));
        Outcome("c1-tl-dictionary-of-groups", () => Show(a.ToLookup(x => x % 3).ToDictionary(g => g.Key, g => g.Count())));
        Outcome("c1-tl-selector-throws", () => Show(a.ToLookup(x => 12 / (x - 3)).Count));
        Outcome("c1-tl-element-selector-throws", () => Show(a.ToLookup(x => x, x => 12 / (x - 3)).Count));
    }
}
