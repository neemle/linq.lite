#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// LINQ-100 PR 3a-2: DefaultIfEmpty (with and without a value) over an array, a List, a List subclass that reimplements the interface Count, a sealed IList and a sequence, before and after a Where, a Select, an Append, a Prepend and a second DefaultIfEmpty, with
// every terminal (the ones the iterator answers itself, the ones that read its enumerator) and LongCount. Sequences of no item, one, and several, with traced lambdas and a traced source so that a lambda called twice or not at all, an enumerator taken too
// early or not disposed (an empty source keeps its enumerator until the next MoveNext), and a count asked of a collection twice, shows in the log.
internal sealed class DiList : List<int>, ICollection<int>
{
    public DiList(IEnumerable<int> items) : base(items) { }

    int ICollection<int>.Count { get { FamilyLog.Log.Add("di:count"); return base.Count; } }
}

internal static partial class Program
{
    private static bool DiTest(int x) { FamilyLog.Log.Add("p" + x); return x > 3; }

    private static int DiMap(int x) { FamilyLog.Log.Add("m" + x); return x * 2; }

    private static int DiFold(int total, int x) { FamilyLog.Log.Add("f" + total + "," + x); return total * 3 + x; }

    private static IEnumerable<int> DiSequence(int[] items)
    {
        FamilyLog.Log.Add("seq:start");
        try { foreach (var item in items) { FamilyLog.Log.Add("seq:" + item); yield return item; } }
        finally { FamilyLog.Log.Add("seq:end"); }
    }

    // Split in two entries (the trial compilation of a rewrite binds the whole member that holds the site): an array, before and after the other operators, then a List, a subclass, a sealed IList and a sequence.
    [CorpusEntry] static void DefaultIfEmptyStreams()
    {
        var sets = new[] { new int[0], new[] { 3 }, new[] { 4 }, new[] { 2, 3, 5 }, new[] { 4, 3, 5, 6, 9 }, new[] { 1, 1, 1 } };
        foreach (var a in sets)
        {
            var id = a.Length == 0 ? "empty" : string.Join("_", a);
            var list = new List<int>(a);
            var subclass = new DiList(a);
            List<int> view = subclass;
            IEnumerable<int> seq = a;
            var sealedList = new TracedList<int>("tl", a);
            Outcome($"die-count-{id}", () => Show(a.DefaultIfEmpty().Count())); Value($"die-count-log-{id}", TakeLog());
            Outcome($"die-count-value-{id}", () => Show(a.DefaultIfEmpty(9).Count())); Value($"die-count-value-log-{id}", TakeLog());
            Outcome($"die-longcount-{id}", () => Show(a.DefaultIfEmpty().LongCount())); Value($"die-longcount-log-{id}", TakeLog());
            Outcome($"die-longcount-pred-{id}", () => Show(a.DefaultIfEmpty(9).LongCount(x => DiTest(x)))); Value($"die-longcount-pred-log-{id}", TakeLog());
            Outcome($"die-longcount-where-{id}", () => Show(a.Where(x => DiTest(x)).LongCount())); Value($"die-longcount-where-log-{id}", TakeLog());
            Outcome($"die-longcount-list-{id}", () => Show(list.LongCount(x => DiTest(x)))); Value($"die-longcount-list-log-{id}", TakeLog());
            Outcome($"die-longcount-seq-{id}", () => Show(seq.Select(x => DiMap(x)).LongCount())); Value($"die-longcount-seq-log-{id}", TakeLog());
            Outcome($"die-count-pred-{id}", () => Show(a.DefaultIfEmpty(9).Count(x => DiTest(x)))); Value($"die-count-pred-log-{id}", TakeLog());
            Outcome($"die-any-{id}", () => Show(a.DefaultIfEmpty().Any())); Value($"die-any-log-{id}", TakeLog());
            Outcome($"die-any-pred-{id}", () => Show(a.DefaultIfEmpty(9).Any(x => DiTest(x)))); Value($"die-any-pred-log-{id}", TakeLog());
            Outcome($"die-all-{id}", () => Show(a.DefaultIfEmpty(9).All(x => DiTest(x)))); Value($"die-all-log-{id}", TakeLog());
            Outcome($"die-first-{id}", () => Show(a.DefaultIfEmpty(9).First())); Value($"die-first-log-{id}", TakeLog());
            Outcome($"die-first-default-{id}", () => Show(a.DefaultIfEmpty().FirstOrDefault())); Value($"die-first-default-log-{id}", TakeLog());
            Outcome($"die-first-pred-{id}", () => Show(a.DefaultIfEmpty(9).First(x => DiTest(x)))); Value($"die-first-pred-log-{id}", TakeLog());
            Outcome($"die-last-{id}", () => Show(a.DefaultIfEmpty(9).Last())); Value($"die-last-log-{id}", TakeLog());
            Outcome($"die-last-pred-{id}", () => Show(a.DefaultIfEmpty(9).Last(x => DiTest(x)))); Value($"die-last-pred-log-{id}", TakeLog());
            Outcome($"die-last-default-{id}", () => Show(a.DefaultIfEmpty().LastOrDefault())); Value($"die-last-default-log-{id}", TakeLog());
            Outcome($"die-single-{id}", () => Show(a.DefaultIfEmpty(9).Single(x => DiTest(x)))); Value($"die-single-log-{id}", TakeLog());
            Outcome($"die-elementat-{id}", () => Show(a.DefaultIfEmpty(9).ElementAt(0))); Value($"die-elementat-log-{id}", TakeLog());
            Outcome($"die-elementat-one-{id}", () => Show(a.DefaultIfEmpty(9).ElementAt(1))); Value($"die-elementat-one-log-{id}", TakeLog());
            Outcome($"die-elementat-out-{id}", () => Show(a.DefaultIfEmpty(9).ElementAtOrDefault(7))); Value($"die-elementat-out-log-{id}", TakeLog());
            Outcome($"die-contains-{id}", () => Show(a.DefaultIfEmpty(9).Contains(9))); Value($"die-contains-log-{id}", TakeLog());
            Outcome($"die-contains-source-{id}", () => Show(a.DefaultIfEmpty(9).Contains(3))); Value($"die-contains-source-log-{id}", TakeLog());
            Outcome($"die-contains-default-{id}", () => Show(a.DefaultIfEmpty().Contains(0))); Value($"die-contains-default-log-{id}", TakeLog());
            Outcome($"die-contains-missing-{id}", () => Show(a.DefaultIfEmpty(9).Contains(77))); Value($"die-contains-missing-log-{id}", TakeLog());
            Outcome($"die-sum-{id}", () => Show(a.DefaultIfEmpty(9).Sum())); Value($"die-sum-log-{id}", TakeLog());
            Outcome($"die-aggregate-{id}", () => Show(a.DefaultIfEmpty(9).Aggregate((total, x) => DiFold(total, x)))); Value($"die-aggregate-log-{id}", TakeLog());
            Outcome($"die-minby-{id}", () => Show(a.DefaultIfEmpty(9).MinBy(x => DiMap(x) % 4))); Value($"die-minby-log-{id}", TakeLog());
            Outcome($"die-hashset-{id}", () => Show(a.DefaultIfEmpty(9).ToHashSet())); Value($"die-hashset-log-{id}", TakeLog());
            Outcome($"die-where-before-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).Count())); Value($"die-where-before-log-{id}", TakeLog());
            Outcome($"die-where-before-sum-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).Sum())); Value($"die-where-before-sum-log-{id}", TakeLog());
            Outcome($"die-where-before-first-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).First())); Value($"die-where-before-first-log-{id}", TakeLog());
            Outcome($"die-where-before-last-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).Last())); Value($"die-where-before-last-log-{id}", TakeLog());
            Outcome($"die-where-before-elementat-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).ElementAt(1))); Value($"die-where-before-elementat-log-{id}", TakeLog());
            Outcome($"die-where-before-contains-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).Contains(9))); Value($"die-where-before-contains-log-{id}", TakeLog());
            Outcome($"die-where-before-any-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).Any())); Value($"die-where-before-any-log-{id}", TakeLog());
            Outcome($"die-select-before-count-{id}", () => Show(a.Select(x => DiMap(x)).DefaultIfEmpty(9).Count())); Value($"die-select-before-count-log-{id}", TakeLog());
            Outcome($"die-select-before-any-{id}", () => Show(a.Select(x => DiMap(x)).DefaultIfEmpty(9).Any())); Value($"die-select-before-any-log-{id}", TakeLog());
            Outcome($"die-select-before-first-{id}", () => Show(a.Select(x => DiMap(x)).DefaultIfEmpty(9).First())); Value($"die-select-before-first-log-{id}", TakeLog());
            Outcome($"die-select-before-last-{id}", () => Show(a.Select(x => DiMap(x)).DefaultIfEmpty(9).Last())); Value($"die-select-before-last-log-{id}", TakeLog());
            Outcome($"die-select-before-elementat-{id}", () => Show(a.Select(x => DiMap(x)).DefaultIfEmpty(9).ElementAt(0))); Value($"die-select-before-elementat-log-{id}", TakeLog());
            Outcome($"die-select-before-contains-{id}", () => Show(a.Select(x => DiMap(x)).DefaultIfEmpty(9).Contains(6))); Value($"die-select-before-contains-log-{id}", TakeLog());
            Outcome($"die-where-after-{id}", () => Show(a.DefaultIfEmpty(9).Where(x => DiTest(x)).Count())); Value($"die-where-after-log-{id}", TakeLog());
            Outcome($"die-where-after-sum-{id}", () => Show(a.DefaultIfEmpty(9).Where(x => x > 2).Sum())); Value($"die-where-after-sum-log-{id}", TakeLog());
            Outcome($"die-where-after-last-{id}", () => Show(a.DefaultIfEmpty(9).Where(x => DiTest(x)).Last())); Value($"die-where-after-last-log-{id}", TakeLog());
            Outcome($"die-select-after-sum-{id}", () => Show(a.DefaultIfEmpty(9).Select(x => DiMap(x)).Sum())); Value($"die-select-after-sum-log-{id}", TakeLog());
            Outcome($"die-select-after-count-{id}", () => Show(a.DefaultIfEmpty(9).Select(x => DiMap(x)).Count())); Value($"die-select-after-count-log-{id}", TakeLog());
            Outcome($"die-select-after-any-{id}", () => Show(a.DefaultIfEmpty(9).Select(x => DiMap(x)).Any())); Value($"die-select-after-any-log-{id}", TakeLog());
            Outcome($"die-select-after-first-{id}", () => Show(a.DefaultIfEmpty(9).Select(x => DiMap(x)).First())); Value($"die-select-after-first-log-{id}", TakeLog());
            Outcome($"die-select-after-last-{id}", () => Show(a.DefaultIfEmpty(9).Select(x => DiMap(x)).Last())); Value($"die-select-after-last-log-{id}", TakeLog());
            Outcome($"die-select-after-elementat-{id}", () => Show(a.DefaultIfEmpty(9).Select(x => DiMap(x)).ElementAt(0))); Value($"die-select-after-elementat-log-{id}", TakeLog());
            Outcome($"die-select-after-contains-{id}", () => Show(a.DefaultIfEmpty(9).Select(x => DiMap(x)).Contains(18))); Value($"die-select-after-contains-log-{id}", TakeLog());
            Outcome($"die-twice-count-{id}", () => Show(a.DefaultIfEmpty(9).DefaultIfEmpty(8).Count())); Value($"die-twice-count-log-{id}", TakeLog());
            Outcome($"die-twice-first-{id}", () => Show(a.DefaultIfEmpty().DefaultIfEmpty(8).First())); Value($"die-twice-first-log-{id}", TakeLog());
            Outcome($"die-twice-sum-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).DefaultIfEmpty(8).Sum())); Value($"die-twice-sum-log-{id}", TakeLog());
            Outcome($"die-append-count-{id}", () => Show(a.Append(7).DefaultIfEmpty(9).Count())); Value($"die-append-count-log-{id}", TakeLog());
            Outcome($"die-append-first-{id}", () => Show(a.Append(7).DefaultIfEmpty(9).First())); Value($"die-append-first-log-{id}", TakeLog());
            Outcome($"die-prepend-last-{id}", () => Show(a.Prepend(7).DefaultIfEmpty(9).Last())); Value($"die-prepend-last-log-{id}", TakeLog());
            Outcome($"die-append-after-count-{id}", () => Show(a.DefaultIfEmpty(9).Append(7).Count())); Value($"die-append-after-count-log-{id}", TakeLog());
            Outcome($"die-append-after-first-{id}", () => Show(a.DefaultIfEmpty(9).Append(7).First())); Value($"die-append-after-first-log-{id}", TakeLog());
            Outcome($"die-prepend-after-last-{id}", () => Show(a.DefaultIfEmpty(9).Prepend(7).Last())); Value($"die-prepend-after-last-log-{id}", TakeLog());
            Outcome($"die-append-after-toarray-{id}", () => Show(a.DefaultIfEmpty(9).Append(7).ToArray())); Value($"die-append-after-toarray-log-{id}", TakeLog());
            Outcome($"die-where-append-count-{id}", () => Show(a.Where(x => DiTest(x)).Append(7).DefaultIfEmpty(9).Any())); Value($"die-where-append-count-log-{id}", TakeLog());
        }
    }

    // A List, a List subclass, a sealed IList, a sequence, and ToArray, ToList and ToDictionary.
    [CorpusEntry] static void DefaultIfEmptyStreamsOverCollections()
    {
        var sets = new[] { new int[0], new[] { 3 }, new[] { 4 }, new[] { 2, 3, 5 }, new[] { 4, 3, 5, 6, 9 }, new[] { 1, 1, 1 } };
        foreach (var a in sets)
        {
            var id = a.Length == 0 ? "empty" : string.Join("_", a);
            var list = new List<int>(a);
            var subclass = new DiList(a);
            List<int> view = subclass;
            IEnumerable<int> seq = a;
            var sealedList = new TracedList<int>("tl", a);
            Outcome($"die-list-count-{id}", () => Show(list.DefaultIfEmpty(9).Count())); Value($"die-list-count-log-{id}", TakeLog());
            Outcome($"die-list-first-{id}", () => Show(list.DefaultIfEmpty(9).First())); Value($"die-list-first-log-{id}", TakeLog());
            Outcome($"die-list-last-{id}", () => Show(list.DefaultIfEmpty(9).Last())); Value($"die-list-last-log-{id}", TakeLog());
            Outcome($"die-list-elementat-{id}", () => Show(list.DefaultIfEmpty(9).ElementAt(1))); Value($"die-list-elementat-log-{id}", TakeLog());
            Outcome($"die-list-contains-{id}", () => Show(list.DefaultIfEmpty(9).Contains(3))); Value($"die-list-contains-log-{id}", TakeLog());
            Outcome($"die-list-any-{id}", () => Show(list.DefaultIfEmpty(9).Any())); Value($"die-list-any-log-{id}", TakeLog());
            Outcome($"die-list-where-last-{id}", () => Show(list.Where(x => DiTest(x)).DefaultIfEmpty(9).Last())); Value($"die-list-where-last-log-{id}", TakeLog());
            Outcome($"die-list-select-count-{id}", () => Show(list.Select(x => DiMap(x)).DefaultIfEmpty(9).Count())); Value($"die-list-select-count-log-{id}", TakeLog());
            Outcome($"die-subclass-count-{id}", () => Show(view.DefaultIfEmpty(9).Count())); Value($"die-subclass-count-log-{id}", TakeLog());
            Outcome($"die-subclass-first-{id}", () => Show(view.DefaultIfEmpty(9).First())); Value($"die-subclass-first-log-{id}", TakeLog());
            Outcome($"die-subclass-last-{id}", () => Show(view.DefaultIfEmpty(9).Last())); Value($"die-subclass-last-log-{id}", TakeLog());
            Outcome($"die-subclass-elementat-{id}", () => Show(view.DefaultIfEmpty(9).ElementAt(0))); Value($"die-subclass-elementat-log-{id}", TakeLog());
            Outcome($"die-subclass-contains-{id}", () => Show(view.DefaultIfEmpty(9).Contains(9))); Value($"die-subclass-contains-log-{id}", TakeLog());
            Outcome($"die-subclass-any-{id}", () => Show(view.DefaultIfEmpty(9).Any())); Value($"die-subclass-any-log-{id}", TakeLog());
            Outcome($"die-sealed-count-{id}", () => Show(sealedList.DefaultIfEmpty(9).Count())); Value($"die-sealed-count-log-{id}", TakeLog());
            Outcome($"die-sealed-first-{id}", () => Show(sealedList.DefaultIfEmpty(9).First())); Value($"die-sealed-first-log-{id}", TakeLog());
            Outcome($"die-sealed-last-{id}", () => Show(sealedList.DefaultIfEmpty(9).Last())); Value($"die-sealed-last-log-{id}", TakeLog());
            Outcome($"die-sealed-elementat-{id}", () => Show(sealedList.DefaultIfEmpty(9).ElementAt(0))); Value($"die-sealed-elementat-log-{id}", TakeLog());
            Outcome($"die-sealed-contains-{id}", () => Show(sealedList.DefaultIfEmpty(9).Contains(9))); Value($"die-sealed-contains-log-{id}", TakeLog());
            Outcome($"die-sealed-any-{id}", () => Show(sealedList.DefaultIfEmpty(9).Any())); Value($"die-sealed-any-log-{id}", TakeLog());
            Outcome($"die-sealed-toarray-{id}", () => Show(sealedList.DefaultIfEmpty(9).ToArray())); Value($"die-sealed-toarray-log-{id}", TakeLog());
            Outcome($"die-sealed-select-first-{id}", () => Show(sealedList.Select(x => DiMap(x)).DefaultIfEmpty(9).First())); Value($"die-sealed-select-first-log-{id}", TakeLog());
            Outcome($"die-sequence-count-{id}", () => Show(seq.DefaultIfEmpty(9).Count(x => DiTest(x)))); Value($"die-sequence-count-log-{id}", TakeLog());
            Outcome($"die-sequence-sum-{id}", () => Show(seq.DefaultIfEmpty(9).Sum())); Value($"die-sequence-sum-log-{id}", TakeLog());
            Outcome($"die-lazy-first-{id}", () => Show(DiSequence(a).DefaultIfEmpty(9).First(x => DiTest(x)))); Value($"die-lazy-first-log-{id}", TakeLog());
            Outcome($"die-lazy-last-{id}", () => Show(DiSequence(a).DefaultIfEmpty(9).Last(x => DiTest(x)))); Value($"die-lazy-last-log-{id}", TakeLog());
            Outcome($"die-lazy-aggregate-{id}", () => Show(DiSequence(a).DefaultIfEmpty(9).Aggregate((total, x) => DiFold(total, x)))); Value($"die-lazy-aggregate-log-{id}", TakeLog());
            Outcome($"die-toarray-{id}", () => Show(a.DefaultIfEmpty(9).ToArray())); Value($"die-toarray-log-{id}", TakeLog());
            Outcome($"die-toarray-default-{id}", () => Show(a.DefaultIfEmpty().ToArray())); Value($"die-toarray-default-log-{id}", TakeLog());
            Outcome($"die-toarray-where-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).ToArray())); Value($"die-toarray-where-log-{id}", TakeLog());
            Outcome($"die-toarray-select-{id}", () => Show(a.Select(x => DiMap(x)).DefaultIfEmpty(9).ToArray())); Value($"die-toarray-select-log-{id}", TakeLog());
            Outcome($"die-toarray-list-{id}", () => Show(list.DefaultIfEmpty(9).ToArray())); Value($"die-toarray-list-log-{id}", TakeLog());
            Outcome($"die-toarray-sequence-{id}", () => Show(seq.DefaultIfEmpty(9).ToArray())); Value($"die-toarray-sequence-log-{id}", TakeLog());
            Outcome($"die-toarray-selectover-{id}", () => Show(a.DefaultIfEmpty(9).Select(x => DiMap(x)).ToArray())); Value($"die-toarray-selectover-log-{id}", TakeLog());
            Outcome($"die-toarray-selectover-where-{id}", () => Show(a.Where(x => DiTest(x)).DefaultIfEmpty(9).Select(x => DiMap(x)).ToArray())); Value($"die-toarray-selectover-where-log-{id}", TakeLog());
            Outcome($"die-elementat-selectover-{id}", () => Show(a.DefaultIfEmpty(9).Select(x => DiMap(x)).ElementAtOrDefault(3))); Value($"die-elementat-selectover-log-{id}", TakeLog());
            Outcome($"die-tolist-{id}", () => DiCap(a.DefaultIfEmpty(9).ToList())); Value($"die-tolist-log-{id}", TakeLog());
            Outcome($"die-tolist-default-{id}", () => DiCap(a.DefaultIfEmpty().ToList())); Value($"die-tolist-default-log-{id}", TakeLog());
            Outcome($"die-tolist-where-{id}", () => DiCap(a.Where(x => DiTest(x)).DefaultIfEmpty(9).ToList())); Value($"die-tolist-where-log-{id}", TakeLog());
            Outcome($"die-tolist-select-{id}", () => DiCap(a.Select(x => DiMap(x)).DefaultIfEmpty(9).ToList())); Value($"die-tolist-select-log-{id}", TakeLog());
            Outcome($"die-tolist-list-{id}", () => DiCap(list.DefaultIfEmpty(9).ToList())); Value($"die-tolist-list-log-{id}", TakeLog());
            Outcome($"die-tolist-sequence-{id}", () => DiCap(seq.DefaultIfEmpty(9).ToList())); Value($"die-tolist-sequence-log-{id}", TakeLog());
            Outcome($"die-tolist-selectover-{id}", () => DiCap(a.DefaultIfEmpty(9).Select(x => DiMap(x)).ToList())); Value($"die-tolist-selectover-log-{id}", TakeLog());
            Outcome($"die-tolist-selectover-where-{id}", () => DiCap(a.Where(x => DiTest(x)).DefaultIfEmpty(9).Select(x => DiMap(x)).ToList())); Value($"die-tolist-selectover-where-log-{id}", TakeLog());
            Outcome($"die-tolist-sealed-{id}", () => DiCap(sealedList.DefaultIfEmpty(9).ToList())); Value($"die-tolist-sealed-log-{id}", TakeLog());
            Outcome($"die-todictionary-{id}", () => DiDictionary(a.DefaultIfEmpty(9).ToDictionary(x => DiKey(x)))); Value($"die-todictionary-log-{id}", TakeLog());
            Outcome($"die-todictionary-where-{id}", () => DiDictionary(a.Where(x => DiTest(x)).DefaultIfEmpty(9).ToDictionary(x => DiKey(x), x => DiMap(x)))); Value($"die-todictionary-where-log-{id}", TakeLog());
            Outcome($"die-todictionary-selectover-{id}", () => DiDictionary(a.DefaultIfEmpty(9).Select(x => DiMap(x)).ToDictionary(x => DiKey(x)))); Value($"die-todictionary-selectover-log-{id}", TakeLog());
            Outcome($"die-todictionary-list-{id}", () => DiDictionary(list.DefaultIfEmpty(9).ToDictionary(x => DiKey(x)))); Value($"die-todictionary-list-log-{id}", TakeLog());
            Outcome($"die-todictionary-sequence-{id}", () => DiDictionary(seq.DefaultIfEmpty(9).ToDictionary(x => DiKey(x)))); Value($"die-todictionary-sequence-log-{id}", TakeLog());
        }
    }

    private static int diCalls;

    private static int DiKey(int x) { FamilyLog.Log.Add("k" + x); return diCalls++; }

    private static string DiCap(List<int> list) => Show(list) + "#" + list.Capacity;

    private static string DiDictionary<TValue>(Dictionary<int, TValue> dictionary) => Show(dictionary.Select(p => p.Key + "=" + p.Value)) + "#" + dictionary.EnsureCapacity(0);
}
