#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C2 (stream C): what the BCL's Select and Where iterators do with the terminal that follows them. Last, ElementAt and First pick the element first and apply the selectors to that one element only (an
// array or a List is read at the end or at the index, a Where in front of it is scanned from the end for Last), Any of Select stages over an array or a List is answered from the count without calling a selector,
// Count calls every selector. The same over the group and join heads (the group iterator and the C# iterator of a join are read by enumerating). Every row prints the result (or the exception) and the log of every
// traced lambda; the differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC2()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        var lnone = new List<int>();
        // Select over an array and a List.
        Outcome("c2-select-last", () => Show(a.Select(x => T("s", x)).Last())); Value("c2-select-last-log", TakeLog());
        Outcome("c2-select-lastordefault", () => Show(a.Select(x => T("s", x)).LastOrDefault())); Value("c2-select-lastordefault-log", TakeLog());
        Outcome("c2-select-lastordefault-default", () => Show(a.Select(x => T("s", x)).LastOrDefault(-5))); Value("c2-select-lastordefault-default-log", TakeLog());
        Outcome("c2-select-elementat", () => Show(a.Select(x => T("s", x)).ElementAt(2))); Value("c2-select-elementat-log", TakeLog());
        Outcome("c2-select-elementat-out", () => Show(a.Select(x => T("s", x)).ElementAt(20))); Value("c2-select-elementat-out-log", TakeLog());
        Outcome("c2-select-elementat-negative", () => Show(a.Select(x => T("s", x)).ElementAt(-1))); Value("c2-select-elementat-negative-log", TakeLog());
        Outcome("c2-select-elementatordefault", () => Show(a.Select(x => T("s", x)).ElementAtOrDefault(3))); Value("c2-select-elementatordefault-log", TakeLog());
        Outcome("c2-select-elementatordefault-out", () => Show(a.Select(x => T("s", x)).ElementAtOrDefault(20))); Value("c2-select-elementatordefault-out-log", TakeLog());
        Outcome("c2-select-elementatordefault-negative", () => Show(a.Select(x => T("s", x)).ElementAtOrDefault(-3))); Value("c2-select-elementatordefault-negative-log", TakeLog());
        Outcome("c2-select-count", () => Show(a.Select(x => T("s", x)).Count())); Value("c2-select-count-log", TakeLog());
        Outcome("c2-select-longcount", () => Show(a.Select(x => T("s", x)).LongCount())); Value("c2-select-longcount-log", TakeLog());
        Outcome("c2-select-any", () => Show(a.Select(x => T("s", x)).Any())); Value("c2-select-any-log", TakeLog());
        Outcome("c2-select-first", () => Show(a.Select(x => T("s", x)).First())); Value("c2-select-first-log", TakeLog());
        Outcome("c2-select-empty-last", () => Show(none.Select(x => T("s", x)).Last())); Value("c2-select-empty-last-log", TakeLog());
        Outcome("c2-select-empty-lastordefault", () => Show(none.Select(x => T("s", x)).LastOrDefault(-5))); Value("c2-select-empty-lastordefault-log", TakeLog());
        Outcome("c2-select-empty-elementat", () => Show(none.Select(x => T("s", x)).ElementAt(0))); Value("c2-select-empty-elementat-log", TakeLog());
        Outcome("c2-select-empty-count", () => Show(none.Select(x => T("s", x)).Count())); Value("c2-select-empty-count-log", TakeLog());
        Outcome("c2-select-empty-any", () => Show(none.Select(x => T("s", x)).Any())); Value("c2-select-empty-any-log", TakeLog());
        Outcome("c2-select-selector-throws-last", () => Show(a.Select(x => x == 14 ? throw new InvalidOperationException("sel") : x).Last()));
        Outcome("c2-select-selector-throws-count", () => Show(a.Select(x => x == 3 ? throw new InvalidOperationException("sel") : x).Count()));
        Outcome("c2-select-selector-throws-any", () => Show(a.Select(x => x == 4 ? throw new InvalidOperationException("sel") : x).Any()));
        Outcome("c2-select-null-source-last", () => Show(((int[])null!).Select(x => x).Last()));
        Outcome("c2-select-null-source-any", () => Show(((int[])null!).Select(x => x).Any()));
        Outcome("c2-list-select-last", () => Show(la.Select(x => T("s", x)).Last())); Value("c2-list-select-last-log", TakeLog());
        Outcome("c2-list-select-lastordefault", () => Show(la.Select(x => T("s", x)).LastOrDefault())); Value("c2-list-select-lastordefault-log", TakeLog());
        Outcome("c2-list-select-elementat", () => Show(la.Select(x => T("s", x)).ElementAt(4))); Value("c2-list-select-elementat-log", TakeLog());
        Outcome("c2-list-select-elementat-out", () => Show(la.Select(x => T("s", x)).ElementAt(70))); Value("c2-list-select-elementat-out-log", TakeLog());
        Outcome("c2-list-select-elementatordefault", () => Show(la.Select(x => T("s", x)).ElementAtOrDefault(70))); Value("c2-list-select-elementatordefault-log", TakeLog());
        Outcome("c2-list-select-count", () => Show(la.Select(x => T("s", x)).Count())); Value("c2-list-select-count-log", TakeLog());
        Outcome("c2-list-select-any", () => Show(la.Select(x => T("s", x)).Any())); Value("c2-list-select-any-log", TakeLog());
        Outcome("c2-list-select-empty-last", () => Show(lnone.Select(x => T("s", x)).Last())); Value("c2-list-select-empty-last-log", TakeLog());
        Outcome("c2-list-select-empty-any", () => Show(lnone.Select(x => T("s", x)).Any())); Value("c2-list-select-empty-any-log", TakeLog());
        Outcome("c2-list-select-empty-count", () => Show(lnone.Select(x => T("s", x)).Count())); Value("c2-list-select-empty-count-log", TakeLog());
        // Two selectors in a row, and Where in front of the selectors.
        Outcome("c2-select-select-last", () => Show(a.Select(x => T("s1", x)).Select(x => T("s2", x * 2)).Last())); Value("c2-select-select-last-log", TakeLog());
        Outcome("c2-select-select-elementat", () => Show(a.Select(x => T("s1", x)).Select(x => T("s2", x * 2)).ElementAt(1))); Value("c2-select-select-elementat-log", TakeLog());
        Outcome("c2-select-select-count", () => Show(a.Select(x => T("s1", x)).Select(x => T("s2", x * 2)).Count())); Value("c2-select-select-count-log", TakeLog());
        Outcome("c2-select-select-any", () => Show(a.Select(x => T("s1", x)).Select(x => T("s2", x * 2)).Any())); Value("c2-select-select-any-log", TakeLog());
        Outcome("c2-list-select-select-count", () => Show(la.Select(x => T("s1", x)).Select(x => T("s2", x * 2)).Count())); Value("c2-list-select-select-count-log", TakeLog());
        Outcome("c2-where-last", () => Show(a.Where(x => T("w", x) % 2 == 0).Last())); Value("c2-where-last-log", TakeLog());
        Outcome("c2-where-lastordefault", () => Show(a.Where(x => T("w", x) > 100).LastOrDefault(-1))); Value("c2-where-lastordefault-log", TakeLog());
        Outcome("c2-where-last-none", () => Show(a.Where(x => T("w", x) > 100).Last())); Value("c2-where-last-none-log", TakeLog());
        Outcome("c2-list-where-last", () => Show(la.Where(x => T("w", x) % 2 == 1).Last())); Value("c2-list-where-last-log", TakeLog());
        Outcome("c2-where-where-last", () => Show(a.Where(x => T("w1", x) > 1).Where(x => T("w2", x) < 14).Last())); Value("c2-where-where-last-log", TakeLog());
        Outcome("c2-where-select-last", () => Show(a.Where(x => T("w", x) % 2 == 0).Select(x => T("s", x * 10)).Last())); Value("c2-where-select-last-log", TakeLog());
        Outcome("c2-list-where-select-last", () => Show(la.Where(x => T("w", x) % 2 == 0).Select(x => T("s", x * 10)).Last())); Value("c2-list-where-select-last-log", TakeLog());
        Outcome("c2-where-select-lastordefault", () => Show(a.Where(x => T("w", x) > 100).Select(x => T("s", x)).LastOrDefault(-7))); Value("c2-where-select-lastordefault-log", TakeLog());
        Outcome("c2-where-select-elementat", () => Show(a.Where(x => T("w", x) % 2 == 0).Select(x => T("s", x * 10)).ElementAt(1))); Value("c2-where-select-elementat-log", TakeLog());
        Outcome("c2-where-select-elementat-out", () => Show(a.Where(x => T("w", x) % 2 == 0).Select(x => T("s", x * 10)).ElementAt(9))); Value("c2-where-select-elementat-out-log", TakeLog());
        Outcome("c2-where-select-elementatordefault", () => Show(a.Where(x => T("w", x) % 2 == 0).Select(x => T("s", x * 10)).ElementAtOrDefault(9))); Value("c2-where-select-elementatordefault-log", TakeLog());
        Outcome("c2-where-select-count", () => Show(a.Where(x => T("w", x) % 2 == 0).Select(x => T("s", x * 10)).Count())); Value("c2-where-select-count-log", TakeLog());
        Outcome("c2-where-select-any", () => Show(a.Where(x => T("w", x) % 2 == 0).Select(x => T("s", x * 10)).Any())); Value("c2-where-select-any-log", TakeLog());
        Outcome("c2-where-select-first", () => Show(a.Where(x => T("w", x) % 2 == 0).Select(x => T("s", x * 10)).First())); Value("c2-where-select-first-log", TakeLog());
        Outcome("c2-select-where-last", () => Show(a.Select(x => T("s", x * 10)).Where(x => T("w", x) % 20 == 0).Last())); Value("c2-select-where-last-log", TakeLog());
        Outcome("c2-select-where-count", () => Show(a.Select(x => T("s", x * 10)).Where(x => T("w", x) % 20 == 0).Count())); Value("c2-select-where-count-log", TakeLog());
        Outcome("c2-select-where-any", () => Show(a.Select(x => T("s", x * 10)).Where(x => T("w", x) % 20 == 0).Any())); Value("c2-select-where-any-log", TakeLog());
        Outcome("c2-select-where-select-last", () => Show(a.Select(x => T("s1", x * 10)).Where(x => T("w", x) % 20 == 0).Select(x => T("s2", x + 1)).Last())); Value("c2-select-where-select-last-log", TakeLog());
        // SequenceEqual after a stage: the first sequence is a LINQ iterator (never a collection), so the two enumerators are walked together; the second operand is an array or a List.
        int[] sameWhere = { 4, 2, 4, 14 };
        var listWhere = new List<int>(sameWhere);
        IEqualityComparer<int> comparer = new TraceComparer();
        Outcome("c2-seq-where-equal", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(sameWhere))); Value("c2-seq-where-equal-log", TakeLog());
        Outcome("c2-seq-where-different", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(new[] { 4, 2, 5, 14 }))); Value("c2-seq-where-different-log", TakeLog());
        Outcome("c2-seq-where-shorter", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(new[] { 4, 2 }))); Value("c2-seq-where-shorter-log", TakeLog());
        Outcome("c2-seq-where-longer", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(new[] { 4, 2, 4, 14, 9 }))); Value("c2-seq-where-longer-log", TakeLog());
        Outcome("c2-seq-where-empty-second", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(Array.Empty<int>()))); Value("c2-seq-where-empty-second-log", TakeLog());
        Outcome("c2-seq-where-none-empty", () => Show(a.Where(x => T("w", x) > 100).SequenceEqual(Array.Empty<int>()))); Value("c2-seq-where-none-empty-log", TakeLog());
        Outcome("c2-seq-empty-root-empty", () => Show(none.Where(x => T("w", x) > 100).SequenceEqual(Array.Empty<int>()))); Value("c2-seq-empty-root-empty-log", TakeLog());
        Outcome("c2-seq-empty-root-second", () => Show(none.Select(x => T("s", x)).SequenceEqual(new[] { 1 }))); Value("c2-seq-empty-root-second-log", TakeLog());
        Outcome("c2-seq-where-list-second", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(listWhere))); Value("c2-seq-where-list-second-log", TakeLog());
        Outcome("c2-seq-where-list-second-different", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(new List<int> { 4, 2 }))); Value("c2-seq-where-list-second-different-log", TakeLog());
        Outcome("c2-seq-where-comparer", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(sameWhere, comparer))); Value("c2-seq-where-comparer-log", TakeLog());
        Outcome("c2-seq-where-comparer-different", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(new[] { 4, 2, 5 }, comparer))); Value("c2-seq-where-comparer-different-log", TakeLog());
        Outcome("c2-seq-where-null-comparer", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual(sameWhere, null))); Value("c2-seq-where-null-comparer-log", TakeLog());
        Outcome("c2-seq-null-second", () => Show(a.Where(x => T("w", x) % 2 == 0).SequenceEqual((int[])null!))); Value("c2-seq-null-second-log", TakeLog());
        Outcome("c2-seq-null-first", () => Show(((int[])null!).Where(x => T("w", x) % 2 == 0).SequenceEqual(sameWhere))); Value("c2-seq-null-first-log", TakeLog());
        Outcome("c2-seq-null-both", () => Show(((int[])null!).Where(x => T("w", x) % 2 == 0).SequenceEqual((int[])null!)));
        Outcome("c2-seq-select-equal", () => Show(a.Select(x => T("s", x % 3)).SequenceEqual(new[] { 1, 1, 0, 1, 2, 1, 2 }))); Value("c2-seq-select-equal-log", TakeLog());
        Outcome("c2-seq-select-throws", () => Show(a.Select(x => x == 2 ? throw new InvalidOperationException("sel") : x).SequenceEqual(a)));
        Outcome("c2-seq-list-where", () => Show(la.Where(x => T("w", x) > 2).SequenceEqual(new[] { 4, 3, 4, 14 }))); Value("c2-seq-list-where-log", TakeLog());
        Outcome("c2-seq-distinct", () => Show(a.Distinct().SequenceEqual(new[] { 4, 1, 3, 2, 14 }))); Value("c2-seq-distinct-log", TakeLog());
        Outcome("c2-seq-orderby", () => Show(a.OrderBy(x => T("ok", x)).SequenceEqual(new[] { 1, 1, 2, 3, 4, 4, 14 }))); Value("c2-seq-orderby-log", TakeLog());
        Outcome("c2-seq-reverse", () => Show(a.Reverse().SequenceEqual(new[] { 14, 4, 2, 1, 3, 1, 4 })));
        Outcome("c2-seq-traced-where", () => Show(new TracedSource<int>("src", 1, 2, 3).Where(x => T("w", x) > 1).SequenceEqual(new[] { 2, 3 }))); Value("c2-seq-traced-where-log", TakeLog());
        Outcome("c2-seq-traced-where-early", () => Show(new TracedSource<int>("src", 1, 2, 3).Where(x => T("w", x) > 1).SequenceEqual(new[] { 9 }))); Value("c2-seq-traced-where-early-log", TakeLog());
        Outcome("c2-seq-gb-groups", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => g.Key).SequenceEqual(new[] { 1, 0, 2 }))); Value("c2-seq-gb-groups-log", TakeLog());
        Outcome("c2-seq-gb-result", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).SequenceEqual(new[] { 1, 0, 2 }))); Value("c2-seq-gb-result-log", TakeLog());
        Outcome("c2-seq-gb-result-different", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k)).SequenceEqual(new[] { 1, 5, 2 }))); Value("c2-seq-gb-result-different-log", TakeLog());
        Outcome("c2-seq-join", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SequenceEqual(new[] { 404, 404, 101, 101, 101, 101, 202, 404, 404, 1400 }))); Value("c2-seq-join-log", TakeLog());
        Outcome("c2-seq-join-different", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).SequenceEqual(new[] { 404, 7 }))); Value("c2-seq-join-different-log", TakeLog());
        Outcome("c2-seq-groupjoin", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 10 + ys.Count())).SequenceEqual(new[] { 42, 11 }))); Value("c2-seq-groupjoin-log", TakeLog());
        Outcome("c2-seq-leftjoin", () => Show(a.LeftJoin(b, x => x, y => y, (x, y) => x * 100 + y).SequenceEqual(new[] { 404 }))); Value("c2-seq-leftjoin-log", TakeLog());
        Outcome("c2-seq-rightjoin", () => Show(a.RightJoin(b, x => x, y => y, (x, y) => x * 100 + y).SequenceEqual(new[] { 101 }))); Value("c2-seq-rightjoin-log", TakeLog());
        // ToDictionary sizes its table from the cheap count of the iterator in front of it: Select and the ordering stages pass the count of an array or List on, a Where hides it.
        Outcome("c2-todict-orderby", () => Show(a.Distinct().OrderBy(x => T("ok", x)).ToDictionary(v => T("dk", v)).EnsureCapacity(0))); Value("c2-todict-orderby-log", TakeLog());
        Outcome("c2-todict-orderby-array", () => Show(a.OrderBy(x => T("ok", x)).Select(x => x).ToDictionary(v => T("dk", v), v => T("de", v)).Count)); Value("c2-todict-orderby-array-log", TakeLog());
        Outcome("c2-todict-orderby-capacity", () => Show(b.OrderBy(x => x).ToDictionary(v => v * 10 + 1).EnsureCapacity(0))); Value("c2-todict-orderby-capacity-log", TakeLog());
        Outcome("c2-todict-orderby-list-capacity", () => Show(new List<int> { 5, 3, 9 }.OrderByDescending(x => x).ToDictionary(v => v).EnsureCapacity(0)));
        Outcome("c2-todict-order-capacity", () => Show(b.Distinct().Order().ToDictionary(v => v).EnsureCapacity(0)));
        Outcome("c2-todict-reverse-capacity", () => Show(b.Reverse().ToDictionary(v => v * 100 + v).EnsureCapacity(0)));
        Outcome("c2-todict-select-orderby-capacity", () => Show(b.Select(x => x * 3).OrderBy(x => x).ToDictionary(v => v).EnsureCapacity(0)));
        Outcome("c2-todict-orderby-select-capacity", () => Show(b.OrderBy(x => x).Select(x => x * 3).ToDictionary(v => v).EnsureCapacity(0)));
        Outcome("c2-todict-orderby-thenby-capacity", () => Show(b.OrderBy(x => x % 2).ThenBy(x => x).ToDictionary(v => v).EnsureCapacity(0)));
        Outcome("c2-todict-orderby-where-capacity", () => Show(b.OrderBy(x => x).Where(x => x > 1).ToDictionary(v => v).EnsureCapacity(0))); Value("c2-todict-orderby-where-capacity-log", TakeLog());
        Outcome("c2-todict-where-orderby-capacity", () => Show(b.Where(x => x > 1).OrderBy(x => x).ToDictionary(v => v).EnsureCapacity(0)));
        Outcome("c2-todict-orderby-empty", () => Show(none.OrderBy(x => T("ok", x)).ToDictionary(v => T("dk", v)).Count)); Value("c2-todict-orderby-empty-log", TakeLog());
        Outcome("c2-todict-orderby-empty-list", () => Show(lnone.OrderBy(x => T("ok", x)).ToDictionary(v => T("dk", v)).EnsureCapacity(0)));
        Outcome("c2-todict-orderby-duplicate", () => Show(a.OrderBy(x => x).ToDictionary(v => v)));
        Outcome("c2-todict-orderby-comparer", () => Show(b.OrderBy(x => x).ToDictionary(v => v, comparer).Count)); Value("c2-todict-orderby-comparer-log", TakeLog());
        Outcome("c2-todict-orderby-null", () => Show(((int[])null!).OrderBy(x => x).ToDictionary(v => v).Count));
        // The group iterator as the head: its own Count is the lookup's, a Select over it takes the first, last or indexed group first and selects that one.
        Outcome("c2-gb-select-last", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Last())); Value("c2-gb-select-last-log", TakeLog());
        Outcome("c2-gb-select-last-pred", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Last(v => T("p", v) > 0))); Value("c2-gb-select-last-pred-log", TakeLog());
        Outcome("c2-gb-select-lastordefault", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).LastOrDefault(-1))); Value("c2-gb-select-lastordefault-log", TakeLog());
        Outcome("c2-gb-select-elementat", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ElementAt(2))); Value("c2-gb-select-elementat-log", TakeLog());
        Outcome("c2-gb-select-elementat-first", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ElementAt(0))); Value("c2-gb-select-elementat-first-log", TakeLog());
        Outcome("c2-gb-select-elementat-out", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ElementAt(20))); Value("c2-gb-select-elementat-out-log", TakeLog());
        Outcome("c2-gb-select-elementat-negative", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ElementAt(-1))); Value("c2-gb-select-elementat-negative-log", TakeLog());
        Outcome("c2-gb-select-elementatordefault", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ElementAtOrDefault(20))); Value("c2-gb-select-elementatordefault-log", TakeLog());
        Outcome("c2-gb-select-count", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Count())); Value("c2-gb-select-count-log", TakeLog());
        Outcome("c2-gb-select-longcount", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).LongCount())); Value("c2-gb-select-longcount-log", TakeLog());
        Outcome("c2-gb-select-any", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Any())); Value("c2-gb-select-any-log", TakeLog());
        Outcome("c2-gb-select-todictionary", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).ToDictionary(v => T("dk", v)))); Value("c2-gb-select-todictionary-log", TakeLog());
        Outcome("c2-gb-select-todictionary-element", () => Show(a.GroupBy(x => T("k", x % 3), x => T("e", x)).Select(g => T("sel", g.Key)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("c2-gb-select-todictionary-element-log", TakeLog());
        Outcome("c2-gb-where-select-last", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).Select(g => T("sel", g.Key)).Last())); Value("c2-gb-where-select-last-log", TakeLog());
        Outcome("c2-gb-where-select-elementat", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).Select(g => T("sel", g.Key)).ElementAt(1))); Value("c2-gb-where-select-elementat-log", TakeLog());
        Outcome("c2-gb-where-select-count", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).Select(g => T("sel", g.Key)).Count())); Value("c2-gb-where-select-count-log", TakeLog());
        Outcome("c2-gb-where-select-any", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).Select(g => T("sel", g.Key)).Any())); Value("c2-gb-where-select-any-log", TakeLog());
        Outcome("c2-gb-where-select-todictionary", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).Select(g => T("sel", g.Key)).ToDictionary(v => T("dk", v)))); Value("c2-gb-where-select-todictionary-log", TakeLog());
        Outcome("c2-gb-select-where-last", () => Show(a.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Where(v => T("w", v) != 1).Last())); Value("c2-gb-select-where-last-log", TakeLog());
        Outcome("c2-gb-list-select-last", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Last())); Value("c2-gb-list-select-last-log", TakeLog());
        Outcome("c2-gb-list-select-count", () => Show(la.GroupBy(x => T("k", x % 3)).Select(g => T("sel", g.Key)).Count())); Value("c2-gb-list-select-count-log", TakeLog());
        Outcome("c2-gb-result-select-last", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 10)).Select(v => T("sel", v)).Last())); Value("c2-gb-result-select-last-log", TakeLog());
        Outcome("c2-gb-result-select-count", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 10)).Select(v => T("sel", v)).Count())); Value("c2-gb-result-select-count-log", TakeLog());
        Outcome("c2-gb-result-select-any", () => Show(a.GroupBy(x => T("k", x % 3), (k, g) => T("rs", k * 10)).Select(v => T("sel", v)).Any())); Value("c2-gb-result-select-any-log", TakeLog());
        Outcome("c2-gb-traced-select-last", () => Show(new TracedSource<int>("src", 3, 1, 2, 1).GroupBy(x => T("k", x)).Select(g => T("sel", g.Key)).Last())); Value("c2-gb-traced-select-last-log", TakeLog());
        Outcome("c2-gb-traced-select-any", () => Show(new TracedSource<int>("src", 3, 1, 2, 1).GroupBy(x => T("k", x)).Select(g => T("sel", g.Key)).Any())); Value("c2-gb-traced-select-any-log", TakeLog());
        Outcome("c2-gb-traced-empty-select-last", () => Show(new TracedSource<int>("src").GroupBy(x => T("k", x)).Select(g => T("sel", g.Key)).Last())); Value("c2-gb-traced-empty-select-last-log", TakeLog());
        // The join heads: a C# iterator, read by enumerating; the Select over it picks first as well.
        Outcome("c2-join-select-last", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Last())); Value("c2-join-select-last-log", TakeLog());
        Outcome("c2-join-select-lastordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).LastOrDefault(-1))); Value("c2-join-select-lastordefault-log", TakeLog());
        Outcome("c2-join-select-elementat", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ElementAt(2))); Value("c2-join-select-elementat-log", TakeLog());
        Outcome("c2-join-select-elementatordefault", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).ElementAtOrDefault(40))); Value("c2-join-select-elementatordefault-log", TakeLog());
        Outcome("c2-join-select-count", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Count())); Value("c2-join-select-count-log", TakeLog());
        Outcome("c2-join-select-longcount", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).LongCount())); Value("c2-join-select-longcount-log", TakeLog());
        Outcome("c2-join-select-any", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Any())); Value("c2-join-select-any-log", TakeLog());
        Outcome("c2-join-select-todictionary", () => Show(a.Join(b, x => x, y => y, (x, y) => x * 100 + y).Select(v => T("s", v)).ToDictionary(v => T("dk", v)))); Value("c2-join-select-todictionary-log", TakeLog());
        Outcome("c2-join-select-todictionary-element", () => Show(a.Join(b, x => x, y => y, (x, y) => x * 100 + y).Select(v => T("s", v)).ToDictionary(v => T("dk", v), v => T("de", v)))); Value("c2-join-select-todictionary-element-log", TakeLog());
        Outcome("c2-join-where-select-last", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Select(v => T("s", v)).Last())); Value("c2-join-where-select-last-log", TakeLog());
        Outcome("c2-join-where-select-elementat", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) % 2 == 0).Select(v => T("s", v)).ElementAt(1))); Value("c2-join-where-select-elementat-log", TakeLog());
        Outcome("c2-join-traced-select-last", () => Show(new TracedSource<int>("outer", 4, 1, 3).Join(new TracedSource<int>("inner", 1, 4, 4), x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Last())); Value("c2-join-traced-select-last-log", TakeLog());
        Outcome("c2-join-empty-select-last", () => Show(new TracedSource<int>("outer").Join(new TracedSource<int>("inner", 1, 4), x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Last())); Value("c2-join-empty-select-last-log", TakeLog());
        Outcome("c2-leftjoin-select-last", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Last())); Value("c2-leftjoin-select-last-log", TakeLog());
        Outcome("c2-rightjoin-select-last", () => Show(a.RightJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v)).Last())); Value("c2-rightjoin-select-last-log", TakeLog());
        Outcome("c2-groupjoin-select-last", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 100 + ys.Count())).Select(v => T("s", v)).Last())); Value("c2-groupjoin-select-last-log", TakeLog());
        Outcome("c2-groupjoin-select-count", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 100 + ys.Count())).Select(v => T("s", v)).Count())); Value("c2-groupjoin-select-count-log", TakeLog());
        Outcome("c2-groupjoin-select-any", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 100 + ys.Count())).Select(v => T("s", v)).Any())); Value("c2-groupjoin-select-any-log", TakeLog());
    }
}
