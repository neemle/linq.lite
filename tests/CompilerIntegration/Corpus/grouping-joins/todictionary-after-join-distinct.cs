#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C24 (stream C): ToDictionary after a join with a Distinct stage after it. The Distinct iterator has no cheap count (DistinctIterator.GetCount(onlyIfCheap: true) is -1) and the join is a C# iterator, so the table is not sized and the
// elements are read through the loop. The differential run compares results, exceptions and logs.
internal static partial class Program
{
    [CorpusEntry] static void BatchC24()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        Outcome("c24-join-distinct-todictionary", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Distinct().ToDictionary(v => T("dk", v)))); Value("c24-join-distinct-todictionary-log", TakeLog());
        Outcome("c24-join-distinct-todictionary-dup", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", y % 3)).Distinct().ToDictionary(v => T("dk", v % 2)))); Value("c24-join-distinct-todictionary-dup-log", TakeLog());
        Outcome("c24-leftjoin-where-distinct-todictionary", () => Show(a.LeftJoin(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Where(v => T("w", v) > 150).Distinct().ToDictionary(v => T("dk", v), v => T("de", v + 1)))); Value("c24-leftjoin-where-distinct-todictionary-log", TakeLog());
        Outcome("c24-groupjoin-distinct-todictionary", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => T("rs", x * 100 + ys.Count())).Distinct().ToDictionary(v => T("dk", v)))); Value("c24-groupjoin-distinct-todictionary-log", TakeLog());
        Outcome("c24-where-join-select-distinct-todictionary", () => Show(a.Where(x => T("w", x) > 1).Join(b, x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Select(v => T("s", v + 1)).Distinct().ToDictionary(v => T("dk", v), v => T("de", v)))); Value("c24-where-join-select-distinct-todictionary-log", TakeLog());
        Outcome("c24-join-distinct-todictionary-empty", () => Show(a.Join(new int[0], x => T("ok", x), y => T("ik", y), (x, y) => T("rs", x * 100 + y)).Distinct().ToDictionary(v => T("dk", v)))); Value("c24-join-distinct-todictionary-empty-log", TakeLog());
    }
}
