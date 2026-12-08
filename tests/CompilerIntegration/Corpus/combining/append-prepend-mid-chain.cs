#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 2: one run of Append and Prepend calls in the middle of a chain (the BCL's AppendPrependIterator: the prepended items, then the source enumerated when they are used up and disposed when it ends,
// then the appended items), with Where, Select, Skip and Take around it. A traced source logs its enumerator's life, so the moment of GetEnumerator and Dispose is part of the claim. Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA2()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        var list = new List<int>(a);
        var empty = new List<int>();
        Outcome("bA2-append-where", () => Show(a.Append(9).Where(x => x > 1).ToArray()));
        Outcome("bA2-prepend-where", () => Show(a.Prepend(9).Where(x => x > 1).ToArray()));
        Outcome("bA2-both-where", () => Show(a.Prepend(7).Append(9).Where(x => x != 1).ToList()));
        Outcome("bA2-prepend-order", () => Show(a.Prepend(1).Prepend(2).Prepend(3).Where(x => true).ToArray()));
        Outcome("bA2-append-order", () => Show(a.Append(1).Append(2).Prepend(0).Append(3).Where(x => true).ToArray()));
        Outcome("bA2-list-append-where", () => Show(list.Append(9).Where(x => x > 1).ToArray()));
        Outcome("bA2-list-prepend-skip", () => Show(list.Prepend(9).Skip(2).ToArray()));
        Outcome("bA2-list-append-take", () => Show(list.Append(9).Take(9).ToArray()));
        Outcome("bA2-skip-past-source", () => Show(list.Append(9).Skip(7).ToArray()));
        Outcome("bA2-take-into-prepend", () => Show(list.Prepend(9).Prepend(8).Take(2).ToArray()));
        Outcome("bA2-empty-source", () => Show(empty.Prepend(9).Append(8).Where(x => true).ToArray()));
        Outcome("bA2-upstream-where", () => Show(a.Where(x => x > 1).Append(0).Where(x => x != 3).ToArray()));
        Outcome("bA2-upstream-select", () => Show(a.Select(x => x * 2).Prepend(-1).Where(x => x != 8).ToList()));
        Outcome("bA2-upstream-where-select", () => Show(a.Where(x => x > 1).Select(x => x + 1).Append(0).Prepend(100).Where(x => x > 0).ToArray()));
        Outcome("bA2-first-pred", () => Show(a.Prepend(9).Where(x => true).First(x => x > 5)));
        Outcome("bA2-first-pred-source", () => Show(a.Append(9).Where(x => true).First(x => x > 13)));
        Outcome("bA2-count-where", () => Show(a.Prepend(9).Where(x => x > 1).Count()));
        Outcome("bA2-any-where", () => Show(a.Append(9).Where(x => x > 100).Any()));
        Outcome("bA2-first-where", () => Show(a.Prepend(9).Where(x => x > 1).First()));
        Outcome("bA2-single-where", () => Show(a.Append(77).Where(x => x > 14).Single()));
        Outcome("bA2-sum-select", () => Show(a.Prepend(9).Select(x => x * 2).Sum()));
        Outcome("bA2-sum-where-select", () => Show(list.Append(9).Where(x => x > 1).Select(x => x * 2).Sum()));
        Outcome("bA2-max", () => Show(a.Prepend(100).Where(x => true).Max()));
        Outcome("bA2-aggregate", () => Show(a.Append(5).Where(x => true).Aggregate(0, (s, x) => s * 2 + x)));
        Outcome("bA2-all", () => Show(a.Prepend(0).Where(x => true).All(x => x < 100)));
        Outcome("bA2-count-predicate", () => Show(a.Prepend(0).Where(x => true).Count(x => x > 1)));
        // The source is enumerated only when the prepended items are used up; a traced source and an early end show it.
        Outcome("bA2-traced-toarray", () => { var t = new TracedSource<int>("t", 1, 2, 3); var r = Show(t.Prepend(0).Append(9).Where(x => true).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA2-traced-first-prepended", () => { var t = new TracedSource<int>("t", 1, 2, 3); var r = Show(t.Prepend(0).Where(x => true).First()); return r + "|" + TakeLog(); });
        Outcome("bA2-traced-first-source", () => { var t = new TracedSource<int>("t", 1, 2, 3); var r = Show(t.Append(0).Where(x => true).First()); return r + "|" + TakeLog(); });
        Outcome("bA2-traced-take", () => { var t = new TracedSource<int>("t", 1, 2, 3); var r = Show(t.Prepend(0).Append(9).Take(2).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA2-traced-take-zero", () => { var t = new TracedSource<int>("t", 1, 2, 3); var r = Show(t.Prepend(0).Take(0).ToArray()); return r + "|" + TakeLog(); });
        Outcome("bA2-traced-appended-after-dispose", () => { var t = new TracedSource<int>("t", 1, 2); var log = new List<string>(); var r = Show(t.Append(9).Where(x => { log.Add("w" + x); return true; }).ToArray()); return r + "|" + string.Join(",", log) + "|" + TakeLog(); });
        Outcome("bA2-traced-sum", () => { var t = new TracedSource<int>("t", 1, 2, 3); var r = Show(t.Prepend(5).Select(x => x + 1).Sum()); return r + "|" + TakeLog(); });
        Outcome("bA2-null-source", () => Show(((int[])null!).Append(1).Where(x => true).ToArray()));
        Outcome("bA2-null-predicate", () => Show(a.Append(1).Where((Func<int, bool>)null!).ToArray()));
        Outcome("bA2-reference-types", () => Show(new[] { "a", "bb" }.Prepend("z").Where(s => s.Length > 0).ToArray()));
        Outcome("bA2-null-element", () => Show(new[] { "a", "bb" }.Append(null!).Where(s => true).ToArray()));
        // The source changes while the query runs: the enumerator of a List sees the change (version check) exactly as the BCL's.
        Outcome("bA2-list-grows-in-where", () => { var l = new List<int>(a); return Show(l.Append(9).Where(x => { if (l.Count < 10) l.Add(1); return true; }).ToArray()); });
        Outcome("bA2-list-grows-in-prepended", () => { var l = new List<int>(a); return Show(l.Prepend(9).Where(x => { if (x == 9) l.Add(1); return true; }).ToArray()); });
    }
}
