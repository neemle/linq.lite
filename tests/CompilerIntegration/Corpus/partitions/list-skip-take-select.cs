#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 1: Skip, Take and Select over a List<T> as the BCL's IList partition iterator (IListSkipTakeIterator, IListSkipTakeSelectIterator): the window arithmetic of every step, the terminals the BCL answers from the
// iterator, a list that changes while the query runs, and a list that reports every read of its Count and its indexer (so the number and order of the source's reads are part of the claim). Baseline against Soft is the only claim.
internal sealed class ScaledA1 : List<int>, IList<int>
{
    internal ScaledA1(IEnumerable<int> items) : base(items) { }
    int IList<int>.this[int index] { get => base[index] * 10; set => base[index] = value / 10; }
}

internal sealed class TracedList31 : List<int>, IList<int>
{
    internal static readonly List<string> Log = new();
    internal TracedList31(IEnumerable<int> items) : base(items) { }
    int ICollection<int>.Count { get { Log.Add("Count"); return base.Count; } }
    int IList<int>.this[int index] { get { Log.Add("get" + index); return base[index]; } set => base[index] = value; }
}

internal static partial class Program
{
    static string TakeTraced31() { var text = string.Join(",", TracedList31.Log); TracedList31.Log.Clear(); return text; }

    [CorpusEntry] static void BatchA1()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        var list = new List<int>(a);
        var empty = new List<int>();
        // The window of every step: skips and takes in both orders, past the end, zero, negative, int.MaxValue and the wrap-around of two of them.
        Outcome("bA1-skip", () => Show(list.Skip(2).ToArray()));
        Outcome("bA1-take", () => Show(list.Take(3).ToArray()));
        Outcome("bA1-skip-take", () => Show(list.Skip(1).Take(4).ToArray()));
        Outcome("bA1-take-skip", () => Show(list.Take(5).Skip(2).ToArray()));
        Outcome("bA1-skip-skip", () => Show(list.Skip(2).Skip(2).ToArray()));
        Outcome("bA1-take-take", () => Show(list.Take(5).Take(2).ToArray()));
        Outcome("bA1-take-take-longer", () => Show(list.Take(2).Take(5).ToArray()));
        Outcome("bA1-skip-past-end", () => Show(list.Skip(10).ToArray()));
        Outcome("bA1-take-zero", () => Show(list.Take(0).ToArray()));
        Outcome("bA1-skip-negative", () => Show(list.Skip(-3).ToArray()));
        Outcome("bA1-take-negative", () => Show(list.Take(-1).ToArray()));
        Outcome("bA1-skip-max", () => Show(list.Skip(int.MaxValue).ToArray()));
        Outcome("bA1-skip-max-twice", () => Show(list.Skip(int.MaxValue).Skip(int.MaxValue).ToArray()));
        Outcome("bA1-take-max", () => Show(list.Take(int.MaxValue).ToArray()));
        Outcome("bA1-skip-take-max", () => Show(list.Skip(3).Take(int.MaxValue).ToArray()));
        Outcome("bA1-skip-take-max-skip", () => Show(list.Skip(3).Take(int.MaxValue).Skip(1).ToArray()));
        Outcome("bA1-take-skip-past", () => Show(list.Take(2).Skip(5).ToArray()));
        Outcome("bA1-skip-zero-take", () => Show(list.Skip(0).Take(3).ToArray()));
        Outcome("bA1-skip-take-zero-skip", () => Show(list.Skip(1).Take(0).Skip(1).ToArray()));
        Outcome("bA1-empty-list", () => Show(empty.Skip(1).ToArray()));
        Outcome("bA1-null-source", () => Show(((List<int>)null!).Skip(1).ToArray()));
        // ToList and the terminals of the iterator.
        Outcome("bA1-tolist", () => Show(list.Skip(2).Take(3).ToList()));
        Outcome("bA1-tolist-empty", () => Show(list.Take(0).ToList()));
        Outcome("bA1-count", () => Show(list.Skip(2).Count()));
        Outcome("bA1-count-take", () => Show(list.Take(3).Count()));
        Outcome("bA1-count-empty", () => Show(list.Take(0).Count()));
        Outcome("bA1-any", () => Show(list.Skip(6).Any()));
        Outcome("bA1-any-false", () => Show(list.Skip(7).Any()));
        Outcome("bA1-first", () => Show(list.Skip(2).First()));
        Outcome("bA1-first-empty", () => Show(list.Skip(7).First()));
        Outcome("bA1-first-or-default", () => Show(list.Skip(7).FirstOrDefault()));
        Outcome("bA1-last", () => Show(list.Skip(2).Take(2).Last()));
        Outcome("bA1-last-beyond", () => Show(list.Skip(2).Take(20).Last()));
        Outcome("bA1-last-empty", () => Show(list.Take(0).Last()));
        Outcome("bA1-last-or-default", () => Show(list.Skip(9).LastOrDefault()));
        Outcome("bA1-elementat", () => Show(list.Skip(2).ElementAt(1)));
        Outcome("bA1-elementat-out", () => Show(list.Skip(2).Take(2).ElementAt(2)));
        Outcome("bA1-elementat-negative", () => Show(list.Skip(2).ElementAt(-1)));
        Outcome("bA1-elementat-empty-run", () => Show(list.Take(0).ElementAt(1)));
        Outcome("bA1-elementatordefault", () => Show(list.Skip(2).ElementAtOrDefault(1)));
        Outcome("bA1-elementatordefault-out", () => Show(list.Skip(2).Take(2).ElementAtOrDefault(5)));
        Outcome("bA1-elementatordefault-empty-run", () => Show(list.Take(0).ElementAtOrDefault(1)));
        Outcome("bA1-single", () => Show(list.Skip(6).Single()));
        Outcome("bA1-single-many", () => Show(list.Skip(5).Single()));
        Outcome("bA1-single-none", () => Show(list.Skip(7).Single()));
        Outcome("bA1-singleordefault", () => Show(list.Skip(7).SingleOrDefault()));
        Outcome("bA1-singleordefault-many", () => Show(list.Skip(1).SingleOrDefault()));
        // Select inside the run: the selector runs for the window only, the skipped elements are never selected, one call per element.
        var calls = new List<int>();
        Outcome("bA1-select-toarray", () => { calls.Clear(); var r = list.Skip(2).Select(x => { calls.Add(x); return x * 2; }).ToArray(); return Show(r) + "|" + string.Join(",", calls); });
        Outcome("bA1-select-tolist", () => { calls.Clear(); var r = list.Skip(1).Take(3).Select(x => { calls.Add(x); return x + 1; }).ToList(); return Show(r) + "|" + string.Join(",", calls); });
        Outcome("bA1-select-count", () => { calls.Clear(); var r = list.Skip(2).Select(x => { calls.Add(x); return x; }).Count(); return r + "|" + string.Join(",", calls); });
        Outcome("bA1-select-any", () => { calls.Clear(); var r = list.Skip(2).Select(x => { calls.Add(x); return x; }).Any(); return r + "|" + string.Join(",", calls); });
        Outcome("bA1-select-first", () => { calls.Clear(); var r = list.Skip(2).Select(x => { calls.Add(x); return x; }).First(); return r + "|" + string.Join(",", calls); });
        Outcome("bA1-select-last", () => { calls.Clear(); var r = list.Skip(2).Take(3).Select(x => { calls.Add(x); return x; }).Last(); return r + "|" + string.Join(",", calls); });
        Outcome("bA1-select-elementat", () => { calls.Clear(); var r = list.Skip(1).Select(x => { calls.Add(x); return x; }).ElementAt(2); return r + "|" + string.Join(",", calls); });
        Outcome("bA1-select-elementat-out", () => { calls.Clear(); var r = list.Skip(1).Take(2).Select(x => { calls.Add(x); return x; }).ElementAtOrDefault(5); return r + "|" + string.Join(",", calls); });
        Outcome("bA1-select-empty-elementat", () => Show(list.Take(0).Select(x => x).ElementAt(1)));
        Outcome("bA1-select-single", () => Show(list.Skip(6).Select(x => x * 2).Single()));
        Outcome("bA1-select-then-skip", () => { calls.Clear(); var r = list.Skip(1).Select(x => { calls.Add(x); return x; }).Skip(2).ToArray(); return Show(r) + "|" + string.Join(",", calls); });
        Outcome("bA1-select-then-take", () => { calls.Clear(); var r = list.Take(6).Select(x => { calls.Add(x); return x; }).Take(2).ToArray(); return Show(r) + "|" + string.Join(",", calls); });
        Outcome("bA1-select-select", () => { calls.Clear(); var r = list.Skip(1).Select(x => { calls.Add(x); return x + 1; }).Select(x => { calls.Add(-x); return x * 2; }).Take(3).ToArray(); return Show(r) + "|" + string.Join(",", calls); });
        Outcome("bA1-select-null-selector", () => Show(list.Skip(1).Select((Func<int, int>)null!).ToArray()));
        Outcome("bA1-select-null-source", () => Show(((List<int>)null!).Skip(1).Select(x => x).ToArray()));
        // A stage after the run: the rest of the chain enumerates the iterator.
        Outcome("bA1-where", () => Show(list.Skip(1).Where(x => x > 1).ToArray()));
        Outcome("bA1-where-sum", () => Show(list.Skip(1).Take(5).Where(x => x > 1).Sum()));
        Outcome("bA1-sum", () => Show(list.Skip(2).Sum()));
        Outcome("bA1-sum-selector", () => Show(list.Skip(2).Take(3).Sum(x => x * 2)));
        Outcome("bA1-max", () => Show(list.Skip(2).Max()));
        Outcome("bA1-aggregate", () => Show(list.Skip(1).Take(4).Aggregate(0, (s, x) => s * 2 + x)));
        Outcome("bA1-count-predicate", () => Show(list.Skip(1).Count(x => x > 1)));
        Outcome("bA1-first-predicate", () => Show(list.Skip(1).First(x => x > 2)));
        Outcome("bA1-where-then-skip", () => Show(list.Where(x => x > 1).Skip(2).ToArray()));
        Outcome("bA1-where-then-take", () => Show(list.Where(x => x > 1).Take(2).ToArray()));
        Outcome("bA1-run-where-skip", () => Show(list.Skip(1).Where(x => x > 1).Skip(1).Take(2).ToArray()));
        // The source changes while the query runs: the partition reads the live Count and the indexer, never the version.
        Outcome("bA1-grows-select", () => { var l = new List<int>(a); return Show(l.Skip(1).Select(x => { if (l.Count < 12) l.Add(x); return x; }).ToArray()); });
        Outcome("bA1-shrinks-select", () => { var l = new List<int>(a); return Show(l.Take(5).Select(x => { l.RemoveAt(0); return x; }).ToArray()); });
        Outcome("bA1-grows-sum", () => { var l = new List<int>(a); return Show(l.Skip(1).Sum(x => { if (l.Count < 12) l.Add(1); return x; })); });
        Outcome("bA1-grows-where", () => { var l = new List<int>(a); return Show(l.Skip(2).Where(x => { if (l.Count < 10) l.Add(x); return true; }).ToArray()); });
        Outcome("bA1-shrinks-count-select", () => { var l = new List<int>(a); return Show(l.Skip(1).Select(x => { l.RemoveAt(l.Count - 1); return x; }).Count()); });
        Outcome("bA1-grows-tolist", () => { var l = new List<int>(a); return Show(l.Skip(1).Select(x => { l.Add(x); return x; }).ToList()); });
        Outcome("bA1-where-grows-skip", () => { var l = new List<int>(a); return Show(l.Where(x => { if (l.Count < 10) l.Add(x); return true; }).Skip(1).ToArray()); });
        // A list that logs its reads: the BCL's reads of Count and of the indexer, in order.
        Outcome("bA1-traced-toarray", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = Show(l.Skip(2).Take(3).ToArray()); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-tolist", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = Show(l.Skip(2).ToList()); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-count", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = l.Skip(2).Count(); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-select-count", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = l.Skip(2).Select(x => x).Count(); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-any", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = l.Take(3).Any(); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-first", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = l.Skip(3).First(); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-last", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = l.Skip(3).Take(2).Last(); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-elementat", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = l.Skip(1).ElementAt(2); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-elementatordefault", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = l.Skip(1).ElementAtOrDefault(2); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-single", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = l.Skip(6).Single(); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-sum", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = l.Skip(1).Take(3).Sum(); return r + "|" + TakeTraced31(); });
        Outcome("bA1-traced-where", () => { var l = new TracedList31(a); TracedList31.Log.Clear(); var r = Show(l.Skip(1).Where(x => x > 1).ToArray()); return r + "|" + TakeTraced31(); });
        // A subclass that reimplements IList<T> is called through that implementation (ScaledA1 scales every read by ten).
        Outcome("bA1-subclass-tolist", () => Show(new ScaledA1(a).Skip(2).Take(3).ToList()));
        Outcome("bA1-subclass-first", () => Show(new ScaledA1(a).Skip(2).First()));
        Outcome("bA1-subclass-last", () => Show(new ScaledA1(a).Take(4).Last()));
        Outcome("bA1-subclass-elementat", () => Show(new ScaledA1(a).Skip(1).ElementAt(2)));
        Outcome("bA1-subclass-single", () => Show(new ScaledA1(a).Skip(6).Single()));
        Outcome("bA1-subclass-select", () => Show(new ScaledA1(a).Skip(1).Select(x => x + 1).ToArray()));
        Outcome("bA1-subclass-sum", () => Show(new ScaledA1(a).Skip(1).Sum()));
    }
}
