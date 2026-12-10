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

// A sequence whose enumerator cannot be disposed: each call is logged with its number and throws.
internal sealed class ApStuck(int[] items) : IEnumerable<int>
{
    private int disposals;

    public IEnumerator<int> GetEnumerator() => new Cursor(this, items);

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class Cursor(ApStuck owner, int[] items) : IEnumerator<int>
    {
        private int index = -1;

        public int Current => items[index];

        object System.Collections.IEnumerator.Current => Current;

        public bool MoveNext() => ++index < items.Length;

        public void Reset() => index = -1;

        public void Dispose()
        {
            FamilyLog.Log.Add("stuck:dispose" + ++owner.disposals);
            throw new InvalidOperationException("dispose " + owner.disposals);
        }
    }
}

internal static partial class Program
{
    // LINQ-100 PR 3a-4: a source whose disposal throws at its end. The iterator disposes it there and again when the
    // terminal disposes the iterator; a First that stops before the end disposes it once.
    [CorpusEntry] static void AppendPrependStreamsDisposalThrows()
    {
        var sets = new[] { new int[0], new[] { 4, 3 } };
        foreach (var a in sets)
        {
            var id = a.Length == 0 ? "empty" : string.Join("_", a);
            IEnumerable<int> counted = new ApStuck(a), summed = new ApStuck(a), stopped = new ApStuck(a);
            Outcome($"app-stuck-longcount-{id}", () => Show(counted.Append(9).LongCount()));
            Value($"app-stuck-longcount-log-{id}", TakeLog());
            Outcome($"app-stuck-sum-{id}", () => Show(summed.Prepend(9).Sum()));
            Value($"app-stuck-sum-log-{id}", TakeLog());
            Outcome($"app-stuck-first-{id}", () => Show(stopped.Append(9).First(x => ApTest(x))));
            Value($"app-stuck-first-log-{id}", TakeLog());
        }
    }

    private static bool ApTest(int x) { FamilyLog.Log.Add("p" + x); return x > 3; }

    private static int ApMap(int x) { FamilyLog.Log.Add("m" + x); return x * 2; }

    private static int ApFold(int total, int x) { FamilyLog.Log.Add("f" + total + "," + x); return total * 3 + x; }

    private static IEnumerable<int> ApSequence(int[] items)
    {
        FamilyLog.Log.Add("seq:start");
        try { foreach (var item in items) { FamilyLog.Log.Add("seq:" + item); yield return item; } }
        finally { FamilyLog.Log.Add("seq:end"); }
    }

    // Split in three entries (the trial compilation of a rewrite binds the whole member that holds the site): the terminals that read the iterator through its enumerator and the ones it answers itself.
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
        }
    }

    // ToArray, ToList and the capacity of ToDictionary of the iterator, a sequence whose class the static type does not tell (the first of the two entries that follow).
    [CorpusEntry] static void AppendPrependStreamsToCollection()
    {
        var sets = new[] { new int[0], new[] { 3 }, new[] { 4 }, new[] { 2, 3, 5 }, new[] { 4, 3, 5, 6, 9 }, new[] { 1, 1, 1 } };
        foreach (var a in sets)
        {
            var id = a.Length == 0 ? "empty" : string.Join("_", a);
            var list = new List<int>(a);
            var subclass = new ApList(a);
            List<int> view = subclass;
            IEnumerable<int> seq = a;
            // LINQ-100 PR 3a-1c: ToArray and ToList of the iterator (an array and a list of the cheap count, the values around the copy of what it wraps; a growth buffer when it has none), the capacity of ToDictionary, a Select over the iterator, an Append
            // over a sequence that holds another iterator, and a sequence whose class the static type does not tell.
            var sealedList = new TracedList<int>("tl", a);
            Outcome($"app-toarray-{id}", () => Show(a.Prepend(7).Append(3).ToArray())); Value($"app-toarray-log-{id}", TakeLog());
            Outcome($"app-toarray-append-{id}", () => Show(a.Append(7).ToArray())); Value($"app-toarray-append-log-{id}", TakeLog());
            Outcome($"app-toarray-prepend-{id}", () => Show(a.Prepend(7).ToArray())); Value($"app-toarray-prepend-log-{id}", TakeLog());
            Outcome($"app-toarray-many-{id}", () => Show(a.Append(7).Prepend(1).Append(8).Prepend(2).ToArray())); Value($"app-toarray-many-log-{id}", TakeLog());
            Outcome($"app-toarray-where-{id}", () => Show(a.Where(x => ApTest(x)).Prepend(7).ToArray())); Value($"app-toarray-where-log-{id}", TakeLog());
            Outcome($"app-toarray-select-{id}", () => Show(a.Select(x => ApMap(x)).Append(7).Append(8).ToArray())); Value($"app-toarray-select-log-{id}", TakeLog());
            Outcome($"app-toarray-list-{id}", () => Show(list.Prepend(7).Append(3).ToArray())); Value($"app-toarray-list-log-{id}", TakeLog());
            Outcome($"app-toarray-list-select-{id}", () => Show(list.Select(x => ApMap(x)).Append(3).ToArray())); Value($"app-toarray-list-select-log-{id}", TakeLog());
            Outcome($"app-toarray-subclass-{id}", () => Show(view.Append(7).ToArray())); Value($"app-toarray-subclass-log-{id}", TakeLog());
            Outcome($"app-toarray-sealed-{id}", () => Show(sealedList.Prepend(7).ToArray())); Value($"app-toarray-sealed-log-{id}", TakeLog());
            Outcome($"app-toarray-sequence-{id}", () => Show(seq.Append(7).ToArray())); Value($"app-toarray-sequence-log-{id}", TakeLog());
            Outcome($"app-toarray-lazy-{id}", () => Show(ApSequence(a).Prepend(7).Append(3).ToArray())); Value($"app-toarray-lazy-log-{id}", TakeLog());
            Outcome($"app-tolist-append-{id}", () => ApCap(a.Append(7).ToList())); Value($"app-tolist-append-log-{id}", TakeLog());
            Outcome($"app-tolist-prepend-{id}", () => ApCap(a.Prepend(7).ToList())); Value($"app-tolist-prepend-log-{id}", TakeLog());
            Outcome($"app-tolist-many-{id}", () => ApCap(a.Append(7).Prepend(1).Append(8).Prepend(2).ToList())); Value($"app-tolist-many-log-{id}", TakeLog());
            Outcome($"app-tolist-where-{id}", () => ApCap(a.Where(x => ApTest(x)).Prepend(7).Append(6).ToList())); Value($"app-tolist-where-log-{id}", TakeLog());
            Outcome($"app-tolist-select-{id}", () => ApCap(a.Select(x => ApMap(x)).Append(7).ToList())); Value($"app-tolist-select-log-{id}", TakeLog());
            Outcome($"app-tolist-list-{id}", () => ApCap(list.Prepend(7).Append(3).ToList())); Value($"app-tolist-list-log-{id}", TakeLog());
            Outcome($"app-tolist-subclass-{id}", () => ApCap(view.Append(7).ToList())); Value($"app-tolist-subclass-log-{id}", TakeLog());
            Outcome($"app-tolist-sealed-{id}", () => ApCap(sealedList.Prepend(7).Append(3).ToList())); Value($"app-tolist-sealed-log-{id}", TakeLog());
            Outcome($"app-tolist-sequence-{id}", () => ApCap(seq.Append(7).ToList())); Value($"app-tolist-sequence-log-{id}", TakeLog());
            Outcome($"app-tolist-lazy-{id}", () => ApCap(ApSequence(a).Append(7).Prepend(2).ToList())); Value($"app-tolist-lazy-log-{id}", TakeLog());
            Outcome($"app-todictionary-{id}", () => ApDictionary(a.Append(7).ToDictionary(x => ApKey(x)))); Value($"app-todictionary-log-{id}", TakeLog());
            Outcome($"app-todictionary-prepend-{id}", () => ApDictionary(a.Prepend(7).Append(8).ToDictionary(x => ApKey(x), x => ApMap(x)))); Value($"app-todictionary-prepend-log-{id}", TakeLog());
            Outcome($"app-todictionary-where-{id}", () => ApDictionary(a.Where(x => ApTest(x)).Prepend(7).ToDictionary(x => ApKey(x)))); Value($"app-todictionary-where-log-{id}", TakeLog());
            Outcome($"app-todictionary-select-{id}", () => ApDictionary(a.Select(x => ApMap(x)).Append(7).ToDictionary(x => ApKey(x)))); Value($"app-todictionary-select-log-{id}", TakeLog());
            Outcome($"app-todictionary-list-{id}", () => ApDictionary(list.Append(7).ToDictionary(x => ApKey(x)))); Value($"app-todictionary-list-log-{id}", TakeLog());
            Outcome($"app-todictionary-sequence-{id}", () => ApDictionary(seq.Append(7).ToDictionary(x => ApKey(x)))); Value($"app-todictionary-sequence-log-{id}", TakeLog());
        }
    }

    // A Select over the iterator, nested Append and Prepend, and the views of an unknown class.
    [CorpusEntry] static void AppendPrependStreamsSelectOver()
    {
        var sets = new[] { new int[0], new[] { 3 }, new[] { 4 }, new[] { 2, 3, 5 }, new[] { 4, 3, 5, 6, 9 }, new[] { 1, 1, 1 } };
        foreach (var a in sets)
        {
            var id = a.Length == 0 ? "empty" : string.Join("_", a);
            var list = new List<int>(a);
            var subclass = new ApList(a);
            List<int> view = subclass;
            IEnumerable<int> seq = a;
            var views = new IEnumerable<int>[] { seq, list, a, a.Select(x => x), new Queue<int>(a) };
            Outcome($"app-selectover-count-{id}", () => Show(a.Append(7).Select(x => ApMap(x)).Count())); Value($"app-selectover-count-log-{id}", TakeLog());
            Outcome($"app-selectover-any-{id}", () => Show(a.Append(7).Select(x => ApMap(x)).Any())); Value($"app-selectover-any-log-{id}", TakeLog());
            Outcome($"app-selectover-any-where-{id}", () => Show(a.Where(x => ApTest(x)).Append(7).Select(x => ApMap(x)).Any())); Value($"app-selectover-any-where-log-{id}", TakeLog());
            Outcome($"app-selectover-first-{id}", () => Show(a.Append(7).Select(x => ApMap(x)).First())); Value($"app-selectover-first-log-{id}", TakeLog());
            Outcome($"app-selectover-first-prepend-{id}", () => Show(a.Prepend(7).Select(x => ApMap(x)).First())); Value($"app-selectover-first-prepend-log-{id}", TakeLog());
            Outcome($"app-selectover-first-many-{id}", () => Show(a.Prepend(7).Append(1).Select(x => ApMap(x)).FirstOrDefault())); Value($"app-selectover-first-many-log-{id}", TakeLog());
            Outcome($"app-selectover-last-{id}", () => Show(a.Append(7).Select(x => ApMap(x)).Last())); Value($"app-selectover-last-log-{id}", TakeLog());
            Outcome($"app-selectover-last-prepend-{id}", () => Show(a.Prepend(7).Select(x => ApMap(x)).Last())); Value($"app-selectover-last-prepend-log-{id}", TakeLog());
            Outcome($"app-selectover-last-list-{id}", () => Show(list.Prepend(7).Select(x => ApMap(x)).Last())); Value($"app-selectover-last-list-log-{id}", TakeLog());
            Outcome($"app-selectover-elementat-{id}", () => Show(a.Prepend(7).Select(x => ApMap(x)).ElementAt(2))); Value($"app-selectover-elementat-log-{id}", TakeLog());
            Outcome($"app-selectover-elementat-zero-{id}", () => Show(a.Append(7).Select(x => ApMap(x)).ElementAt(0))); Value($"app-selectover-elementat-zero-log-{id}", TakeLog());
            Outcome($"app-selectover-elementat-out-{id}", () => Show(a.Append(7).Select(x => ApMap(x)).ElementAtOrDefault(9))); Value($"app-selectover-elementat-out-log-{id}", TakeLog());
            Outcome($"app-selectover-toarray-{id}", () => Show(a.Append(7).Select(x => ApMap(x)).ToArray())); Value($"app-selectover-toarray-log-{id}", TakeLog());
            Outcome($"app-selectover-toarray-where-{id}", () => Show(a.Where(x => ApTest(x)).Prepend(7).Select(x => ApMap(x)).ToArray())); Value($"app-selectover-toarray-where-log-{id}", TakeLog());
            Outcome($"app-selectover-tolist-{id}", () => ApCap(list.Prepend(7).Select(x => ApMap(x)).ToList())); Value($"app-selectover-tolist-log-{id}", TakeLog());
            Outcome($"app-selectover-tolist-where-{id}", () => ApCap(a.Where(x => ApTest(x)).Append(7).Select(x => ApMap(x)).ToList())); Value($"app-selectover-tolist-where-log-{id}", TakeLog());
            Outcome($"app-selectover-todictionary-{id}", () => ApDictionary(a.Append(7).Select(x => ApMap(x)).ToDictionary(x => ApKey(x)))); Value($"app-selectover-todictionary-log-{id}", TakeLog());
            Outcome($"app-selectover-contains-{id}", () => Show(a.Append(7).Select(x => ApMap(x)).Contains(14))); Value($"app-selectover-contains-log-{id}", TakeLog());
            Outcome($"app-selectover-sum-{id}", () => Show(a.Prepend(7).Select(x => ApMap(x)).Select(x => x + 1).Sum())); Value($"app-selectover-sum-log-{id}", TakeLog());
            Outcome($"app-nested-count-{id}", () => Show(a.Append(1).Where(x => ApTest(x)).Append(2).Count())); Value($"app-nested-count-log-{id}", TakeLog());
            Outcome($"app-nested-any-{id}", () => Show(a.Prepend(1).Select(x => ApMap(x)).Prepend(2).Any())); Value($"app-nested-any-log-{id}", TakeLog());
            Outcome($"app-nested-first-{id}", () => Show(a.Append(1).Select(x => ApMap(x)).Append(2).First())); Value($"app-nested-first-log-{id}", TakeLog());
            Outcome($"app-nested-last-{id}", () => Show(a.Prepend(1).Select(x => ApMap(x)).Prepend(2).Last())); Value($"app-nested-last-log-{id}", TakeLog());
            Outcome($"app-nested-elementat-{id}", () => Show(a.Prepend(1).Where(x => ApTest(x)).Prepend(2).ElementAt(1))); Value($"app-nested-elementat-log-{id}", TakeLog());
            Outcome($"app-nested-contains-{id}", () => Show(a.Append(1).Select(x => ApMap(x)).Append(2).Contains(6))); Value($"app-nested-contains-log-{id}", TakeLog());
            Outcome($"app-nested-toarray-{id}", () => Show(a.Append(1).Select(x => ApMap(x)).Append(2).ToArray())); Value($"app-nested-toarray-log-{id}", TakeLog());
            Outcome($"app-nested-toarray-where-{id}", () => Show(a.Prepend(3).Where(x => ApTest(x)).Prepend(4).Append(5).ToArray())); Value($"app-nested-toarray-where-log-{id}", TakeLog());
            Outcome($"app-nested-tolist-{id}", () => ApCap(list.Prepend(1).Select(x => ApMap(x)).Append(2).ToList())); Value($"app-nested-tolist-log-{id}", TakeLog());
            Outcome($"app-nested-tolist-where-{id}", () => ApCap(a.Prepend(3).Where(x => ApTest(x)).Prepend(4).ToList())); Value($"app-nested-tolist-where-log-{id}", TakeLog());
            Outcome($"app-where-over-append-tolist-{id}", () => ApCap(a.Append(7).Where(x => ApTest(x)).ToList())); Value($"app-where-over-append-tolist-log-{id}", TakeLog());
            Outcome($"app-where-over-prepend-list-tolist-{id}", () => ApCap(list.Prepend(7).Where(x => ApTest(x)).ToList())); Value($"app-where-over-prepend-list-tolist-log-{id}", TakeLog());
            Outcome($"app-where-over-subclass-append-tolist-{id}", () => ApCap(view.Where(x => ApTest(x)).Append(7).ToList())); Value($"app-where-over-subclass-append-tolist-log-{id}", TakeLog());
            Outcome($"app-nested-sum-{id}", () => Show(a.Prepend(3).Select(x => ApMap(x)).Append(4).Select(x => x + 1).Append(5).Sum())); Value($"app-nested-sum-log-{id}", TakeLog());
            Outcome($"app-nested-todictionary-{id}", () => ApDictionary(a.Append(1).Select(x => ApMap(x)).Append(2).ToDictionary(x => ApKey(x)))); Value($"app-nested-todictionary-log-{id}", TakeLog());
            // A sequence whose class the static type does not tell: a lazy sequence, a List, an array, a select over an array, a Queue.
            for (var v = 0; v < views.Length; v++)
            {
                var probe = views[v];
                var kind = "v" + v;
                Outcome($"app-view-toarray-{kind}-{id}", () => Show(probe.Append(7).ToArray())); Value($"app-view-toarray-log-{kind}-{id}", TakeLog());
                Outcome($"app-view-toarray-prepend-{kind}-{id}", () => Show(probe.Prepend(7).Append(8).ToArray())); Value($"app-view-toarray-prepend-log-{kind}-{id}", TakeLog());
                Outcome($"app-view-contains-{kind}-{id}", () => Show(probe.Append(7).Contains(3))); Value($"app-view-contains-log-{kind}-{id}", TakeLog());
                Outcome($"app-view-tolist-{kind}-{id}", () => ApCap(probe.Append(7).ToList())); Value($"app-view-tolist-log-{kind}-{id}", TakeLog());
            }
        }
    }

    private static int apCalls;

    private static int ApKey(int x) { FamilyLog.Log.Add("k" + x); return apCalls++; }

    private static string ApCap(List<int> list) => Show(list) + "#" + list.Capacity;

    private static string ApDictionary<TValue>(Dictionary<int, TValue> dictionary) => Show(dictionary.Select(p => p.Key + "=" + p.Value)) + "#" + dictionary.EnsureCapacity(0);
}
