#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 28: operators the matrix listed without a designed reason, and the sources of Skip and Take. Every row prints what System.Linq computes; the differential (Baseline against Soft) is the only claim.
// AsEnumerable in the middle of a chain returns its argument itself, so the BCL operators after it look at the runtime object (an array stays an array, a traced source is enumerated once): the rows
// cover arrays, lists, a traced source, null, a repeated AsEnumerable and the static call form. CountBy and AggregateBy are compiled as deferred producers (Batch29Cases.cs); Shuffle stays on the BCL with a reason
// of its own; the rows print their values and their exceptions. The Skip and Take rows over lists are the observable differences that make the BCL partition different from an enumerator loop (a list that changes while the query runs, a list
// subclass that reimplements the IList<T> members): they must be equal in both builds, whatever the rewrite decides.
internal sealed class Scaled28 : List<int>, IList<int>
{
    internal Scaled28(IEnumerable<int> items) : base(items) { }
    int IList<int>.this[int index] { get => base[index] * 10; set => base[index] = value / 10; }
}

internal static partial class Program
{
    [CorpusEntry] static void Batch28()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        var list = new List<int>(a);
        string?[] words = { "b", "B", "a", "bb", "a" };
        // AsEnumerable in the middle of a chain.
        Line("b28-asenumerable-where", a.AsEnumerable().Where(x => x > 1).ToArray());
        Line("b28-asenumerable-select-list", list.AsEnumerable().Select(x => x * 2).ToArray());
        Value("b28-asenumerable-count", a.AsEnumerable().Count(x => x > 1));
        Value("b28-asenumerable-sum", list.AsEnumerable().Select(x => x + 1).Sum());
        Value("b28-asenumerable-static-call", Enumerable.AsEnumerable(a).Where(x => x > 2).Count());
        Value("b28-asenumerable-twice", a.AsEnumerable().AsEnumerable().Select(x => x).Sum());
        Value("b28-asenumerable-first", list.AsEnumerable().Where(x => x > 2).First());
        Value("b28-asenumerable-after-stage", a.Where(x => x > 1).AsEnumerable().Select(x => x * 3).Sum());
        Outcome("b28-asenumerable-null", () => Show(((int[])null!).AsEnumerable().Where(x => x > 1).ToArray()));
        Outcome("b28-asenumerable-null-list", () => Show(((List<int>)null!).AsEnumerable().Select(x => x).ToArray()));
        Outcome("b28-asenumerable-traced", () => Show(new TracedSource<int>("t", 1, 2, 3).AsEnumerable().Where(x => x > 1).ToArray())); Value("b28-asenumerable-traced-log", TakeLog());
        Outcome("b28-asenumerable-traced-count", () => Show(new TracedSource<int>("t", 1, 2, 3).AsEnumerable().Select(x => x).Count())); Value("b28-asenumerable-traced-count-log", TakeLog());
        Outcome("b28-asenumerable-skip-list", () => Show(list.AsEnumerable().Skip(2).ToArray()));
        Outcome("b28-asenumerable-subclass", () => Show(new Scaled28(a).AsEnumerable().Select(x => x).ToArray()));
        Outcome("b28-asenumerable-root", () => Show(a.AsEnumerable()));
        // CountBy, AggregateBy and Shuffle.
        Line("b28-countby", a.CountBy(x => x % 3).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b28-countby-comparer", words.CountBy(x => x, StringComparer.OrdinalIgnoreCase).Select(p => p.Key + "=" + p.Value).ToArray());
        Outcome("b28-countby-null-selector", () => Show(a.CountBy((Func<int, int>)null!).ToArray()));
        Outcome("b28-countby-null-source", () => Show(((int[])null!).CountBy(x => x).ToArray()));
        Outcome("b28-countby-null-key", () => Show(words.Append(null).CountBy(x => x).Select(p => p.Key + "=" + p.Value).ToArray()));
        Line("b28-aggregateby-seed", a.AggregateBy(x => x % 2, 0, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Line("b28-aggregateby-seed-factory", a.AggregateBy(x => x % 2, key => key * 100, (acc, x) => acc + x).Select(p => p.Key + "=" + p.Value).ToArray());
        Outcome("b28-aggregateby-null-func", () => Show(a.AggregateBy(x => x % 2, 0, (Func<int, int, int>)null!).ToArray()));
        Outcome("b28-aggregateby-overflow", () => Show(new[] { int.MaxValue, 1 }.AggregateBy(x => 0, 0, (acc, x) => checked(acc + x)).ToArray()));
        Line("b28-shuffle-sorted", a.Shuffle().OrderBy(x => x).ToArray());
        Value("b28-shuffle-count", a.Shuffle().Count());
        Value("b28-shuffle-sum", list.Shuffle().Sum());
        // The sources of Skip and Take: the observable differences between the BCL partition and an enumerator loop.
        Outcome("b28-list-skip-grows", () => { var l = new List<int>(a); return Show(l.Skip(1).Select(x => { if (l.Count < 12) l.Add(x); return x; }).ToArray()); });
        Outcome("b28-list-take-shrinks", () => { var l = new List<int>(a); return Show(l.Take(5).Select(x => { l.RemoveAt(0); return x; }).ToArray()); });
        Outcome("b28-list-skip-sum-grows", () => { var l = new List<int>(a); return Show(l.Skip(1).Sum(x => { if (l.Count < 12) l.Add(1); return x; })); });
        Outcome("b28-list-subclass-skip", () => Show(new Scaled28(a).Skip(2).ToArray()));
        Outcome("b28-list-subclass-take", () => Show(new Scaled28(a).Take(3).ToArray()));
        Outcome("b28-list-subclass-skip-count", () => Show(new Scaled28(a).Skip(2).Count()));
        Outcome("b28-list-skip-first", () => Show(list.Skip(2).First()));
        Outcome("b28-list-take-last", () => Show(list.Take(4).Last()));
        Outcome("b28-ilist-skip", () => Show(((IList<int>)list).Skip(3).ToArray()));
        Outcome("b28-array-as-ilist-take", () => Show(((IList<int>)a).Take(2).ToArray()));
    }
}
