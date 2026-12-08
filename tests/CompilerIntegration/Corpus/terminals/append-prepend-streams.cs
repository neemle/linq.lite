#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// LINQ-100 PR 3a-1: Append and Prepend (alone, merged with each other, behind a Where or a Select, followed by a Where) ending in a terminal that reads the iterator through its enumerator: Count, Any, All, First, Last and Single with a predicate, Sum,
// Aggregate, MinBy, ToHashSet. Sequences of every length around one, with traced lambdas and a traced source so that a lambda called twice, not at all or after the exception, and an enumerator taken too early or not disposed, shows in the log; a
// List subclass that reimplements the interface Count is read in the same chains.
internal sealed class ApList : List<int>, ICollection<int>
{
    public ApList(IEnumerable<int> items) : base(items) { }

    int ICollection<int>.Count { get { FamilyLog.Log.Add("ap:count"); return base.Count; } }
}

internal static partial class Program
{
    private static bool ApTest(int x) { FamilyLog.Log.Add("p" + x); return x > 3; }

    private static int ApMap(int x) { FamilyLog.Log.Add("m" + x); return x * 2; }

    private static int ApFold(int total, int x) { FamilyLog.Log.Add("f" + total + "," + x); return total * 3 + x; }

    private static IEnumerable<int> ApSequence(int[] items)
    {
        FamilyLog.Log.Add("seq:start");
        try { foreach (var item in items) { FamilyLog.Log.Add("seq:" + item); yield return item; } }
        finally { FamilyLog.Log.Add("seq:end"); }
    }

    [CorpusEntry] static void AppendPrependStreams()
    {
        var sets = new[] { new int[0], new[] { 3 }, new[] { 4 }, new[] { 2, 3, 5 }, new[] { 4, 3, 5, 6, 9 }, new[] { 1, 1, 1 } };
        foreach (var a in sets)
        {
            var id = a.Length == 0 ? "empty" : string.Join("_", a);
            var list = new List<int>(a);
            var subclass = new ApList(a);
            List<int> view = subclass;
            IEnumerable<int> seq = a;
            Outcome($"app-count-append-{id}", () => Show(a.Append(7).Count(x => ApTest(x)))); Value($"app-count-append-log-{id}", TakeLog());
            Outcome($"app-count-prepend-{id}", () => Show(a.Prepend(7).Count(x => ApTest(x)))); Value($"app-count-prepend-log-{id}", TakeLog());
            Outcome($"app-any-both-{id}", () => Show(a.Prepend(1).Append(8).Any(x => ApTest(x)))); Value($"app-any-both-log-{id}", TakeLog());
            Outcome($"app-all-both-{id}", () => Show(a.Prepend(5).Append(8).All(x => ApTest(x)))); Value($"app-all-both-log-{id}", TakeLog());
            Outcome($"app-first-pred-{id}", () => Show(a.Append(9).First(x => ApTest(x)))); Value($"app-first-pred-log-{id}", TakeLog());
            Outcome($"app-last-pred-{id}", () => Show(a.Prepend(9).Last(x => ApTest(x)))); Value($"app-last-pred-log-{id}", TakeLog());
            Outcome($"app-single-pred-{id}", () => Show(a.Prepend(1).Single(x => ApTest(x)))); Value($"app-single-pred-log-{id}", TakeLog());
            Outcome($"app-sum-{id}", () => Show(a.Append(10).Prepend(20).Sum())); Value($"app-sum-log-{id}", TakeLog());
            Outcome($"app-aggregate-{id}", () => Show(a.Append(2).Aggregate((total, x) => ApFold(total, x)))); Value($"app-aggregate-log-{id}", TakeLog());
            Outcome($"app-aggregate-seed-{id}", () => Show(a.Prepend(2).Append(3).Aggregate(1, (total, x) => ApFold(total, x)))); Value($"app-aggregate-seed-log-{id}", TakeLog());
            Outcome($"app-minby-{id}", () => Show(a.Append(0).Append(11).MinBy(x => ApMap(x) % 4))); Value($"app-minby-log-{id}", TakeLog());
            Outcome($"app-hashset-{id}", () => Show(a.Prepend(4).Append(4).ToHashSet())); Value($"app-hashset-log-{id}", TakeLog());
            Outcome($"app-merged-{id}", () => Show(a.Append(1).Prepend(2).Append(3).Prepend(4).Count(x => ApTest(x)))); Value($"app-merged-log-{id}", TakeLog());
            Outcome($"app-where-append-{id}", () => Show(a.Where(x => ApTest(x)).Append(6).Sum())); Value($"app-where-append-log-{id}", TakeLog());
            Outcome($"app-select-prepend-{id}", () => Show(a.Select(x => ApMap(x)).Prepend(1).Aggregate((total, x) => ApFold(total, x)))); Value($"app-select-prepend-log-{id}", TakeLog());
            Outcome($"app-append-where-{id}", () => Show(a.Append(5).Where(x => ApTest(x)).Sum())); Value($"app-append-where-log-{id}", TakeLog());
            Outcome($"app-prepend-where-pred-{id}", () => Show(a.Prepend(5).Where(x => x > 2).Last(x => ApTest(x)))); Value($"app-prepend-where-pred-log-{id}", TakeLog());
            Outcome($"app-list-{id}", () => Show(list.Append(7).Count(x => ApTest(x)))); Value($"app-list-log-{id}", TakeLog());
            Outcome($"app-list-where-{id}", () => Show(list.Where(x => x != 3).Prepend(7).Sum())); Value($"app-list-where-log-{id}", TakeLog());
            Outcome($"app-subclass-{id}", () => Show(view.Prepend(1).Append(2).Count(x => ApTest(x)))); Value($"app-subclass-log-{id}", TakeLog());
            Outcome($"app-sequence-{id}", () => Show(seq.Append(7).Prepend(1).Count(x => ApTest(x)))); Value($"app-sequence-log-{id}", TakeLog());
            Outcome($"app-lazy-{id}", () => Show(ApSequence(a).Append(7).First(x => ApTest(x)))); Value($"app-lazy-log-{id}", TakeLog());
            Outcome($"app-lazy-prepend-{id}", () => Show(ApSequence(a).Prepend(7).Last(x => ApTest(x)))); Value($"app-lazy-prepend-log-{id}", TakeLog());
            Outcome($"app-lazy-select-{id}", () => Show(ApSequence(a).Select(x => ApMap(x)).Append(1).Sum())); Value($"app-lazy-select-log-{id}", TakeLog());
            // The terminals the iterator answers itself: the count of what it wraps plus its values, the first and the last item, the item at an index, Contains.
            Outcome($"app-count-{id}", () => Show(a.Append(7).Count())); Value($"app-count-log-{id}", TakeLog());
            Outcome($"app-count-where-{id}", () => Show(a.Where(x => ApTest(x)).Prepend(7).Count())); Value($"app-count-where-log-{id}", TakeLog());
            Outcome($"app-count-select-{id}", () => Show(a.Select(x => ApMap(x)).Append(7).Append(8).Count())); Value($"app-count-select-log-{id}", TakeLog());
            Outcome($"app-count-list-{id}", () => Show(list.Append(7).Count())); Value($"app-count-list-log-{id}", TakeLog());
            Outcome($"app-count-subclass-{id}", () => Show(view.Prepend(7).Count())); Value($"app-count-subclass-log-{id}", TakeLog());
            Outcome($"app-any-{id}", () => Show(a.Append(7).Any())); Value($"app-any-log-{id}", TakeLog());
            Outcome($"app-any-select-{id}", () => Show(a.Select(x => ApMap(x)).Prepend(7).Any())); Value($"app-any-select-log-{id}", TakeLog());
            Outcome($"app-any-where-{id}", () => Show(a.Where(x => ApTest(x)).Append(7).Any())); Value($"app-any-where-log-{id}", TakeLog());
            Outcome($"app-first-{id}", () => Show(a.Prepend(7).First())); Value($"app-first-log-{id}", TakeLog());
            Outcome($"app-first-append-{id}", () => Show(a.Append(7).First())); Value($"app-first-append-log-{id}", TakeLog());
            Outcome($"app-first-append-where-{id}", () => Show(a.Where(x => ApTest(x)).Append(7).First())); Value($"app-first-append-where-log-{id}", TakeLog());
            Outcome($"app-first-subclass-{id}", () => Show(view.Append(7).First())); Value($"app-first-subclass-log-{id}", TakeLog());
            Outcome($"app-first-two-{id}", () => Show(a.Append(7).Append(8).FirstOrDefault())); Value($"app-first-two-log-{id}", TakeLog());
            Outcome($"app-last-{id}", () => Show(a.Append(7).Last())); Value($"app-last-log-{id}", TakeLog());
            Outcome($"app-last-prepend-{id}", () => Show(a.Prepend(7).Last())); Value($"app-last-prepend-log-{id}", TakeLog());
            Outcome($"app-last-prepend-where-{id}", () => Show(a.Where(x => ApTest(x)).Prepend(7).Last())); Value($"app-last-prepend-where-log-{id}", TakeLog());
            Outcome($"app-last-prepend-subclass-{id}", () => Show(view.Prepend(7).Last())); Value($"app-last-prepend-subclass-log-{id}", TakeLog());
            Outcome($"app-elementat-{id}", () => Show(a.Prepend(7).ElementAt(1))); Value($"app-elementat-log-{id}", TakeLog());
            Outcome($"app-elementat-zero-{id}", () => Show(a.Prepend(7).ElementAt(0))); Value($"app-elementat-zero-log-{id}", TakeLog());
            Outcome($"app-elementat-select-{id}", () => Show(a.Select(x => ApMap(x)).Prepend(7).ElementAt(2))); Value($"app-elementat-select-log-{id}", TakeLog());
            Outcome($"app-elementat-ordefault-{id}", () => Show(a.Append(7).ElementAtOrDefault(9))); Value($"app-elementat-ordefault-log-{id}", TakeLog());
            Outcome($"app-elementat-list-{id}", () => Show(list.Prepend(7).ElementAt(2))); Value($"app-elementat-list-log-{id}", TakeLog());
            Outcome($"app-contains-{id}", () => Show(a.Append(7).Contains(7))); Value($"app-contains-log-{id}", TakeLog());
            Outcome($"app-contains-source-{id}", () => Show(a.Prepend(7).Contains(3))); Value($"app-contains-source-log-{id}", TakeLog());
            Outcome($"app-contains-missing-{id}", () => Show(a.Append(7).Append(8).Contains(99))); Value($"app-contains-missing-log-{id}", TakeLog());
            Outcome($"app-contains-select-{id}", () => Show(a.Select(x => ApMap(x)).Prepend(7).Contains(6))); Value($"app-contains-select-log-{id}", TakeLog());
            Outcome($"app-contains-list-{id}", () => Show(list.Append(7).Contains(4))); Value($"app-contains-list-log-{id}", TakeLog());
            // The ones still with the old planner: ToArray and ToList of the iterator.
            Outcome($"app-toarray-{id}", () => Show(a.Prepend(7).Append(3).ToArray())); Value($"app-toarray-log-{id}", TakeLog());
        }
    }
}
